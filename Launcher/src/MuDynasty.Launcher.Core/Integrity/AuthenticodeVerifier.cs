// <copyright file="AuthenticodeVerifier.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Win32.SafeHandles;
using MuDynasty.Launcher.Core.Security;

/// <summary>
/// Verifies the signature which is embedded in a file with WinVerifyTrust. A file which Windows only signs
/// through a catalog counts as not signed. Anything which cannot be checked, including a revocation state which
/// is neither online nor cached, is not valid.
/// </summary>
internal sealed class AuthenticodeVerifier : IAuthenticodeVerifier
{
    private const int Success = 0;
    private const int TrustNoSignature = unchecked((int)0x800B0100);
    private const int TrustProviderUnknown = unchecked((int)0x800B0001);
    private const int TrustSubjectFormUnknown = unchecked((int)0x800B0003);
    private const string CommonNameOid = "2.5.4.3";
    private const nint NoWindow = -1;

    private static readonly Guid GenericVerifyV2 = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

    private readonly uint _providerFlags;

    /// <summary>Initializes a new instance of the <see cref="AuthenticodeVerifier"/> class.</summary>
    public AuthenticodeVerifier()
        : this(cacheOnly: false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AuthenticodeVerifier"/> class.</summary>
    /// <param name="cacheOnly">
    /// Whether Windows may only use cached certificates and revocation lists. The check stays complete: without
    /// the cached data it fails. Tests use it to stay off the network.
    /// </param>
    internal AuthenticodeVerifier(bool cacheOnly)
    {
        // Windows uses its cache of revocation lists by itself, so a player who is offline keeps what is cached.
        this._providerFlags = NativeMethods.WinTrustRevocationCheckChain | NativeMethods.WinTrustDisableMd2Md4
            | (cacheOnly ? NativeMethods.WinTrustCacheOnlyUrlRetrieval : 0);
    }

    /// <inheritdoc />
    public AuthenticodeResult Verify(SafeFileHandle file, string displayPath, IReadOnlyList<PinnedPublisher> publishers)
        => this.Check(file, displayPath, publishers).Result;

    /// <summary>Verifies an open file and keeps the status of Windows.</summary>
    /// <param name="file">The open handle of the file.</param>
    /// <param name="displayPath">The path.</param>
    /// <param name="publishers">The accepted publishers.</param>
    /// <returns>The outcome and the status of WinVerifyTrust.</returns>
    internal unsafe (AuthenticodeResult Result, int Status) Check(
        SafeFileHandle file, string displayPath, IReadOnlyList<PinnedPublisher> publishers)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentException.ThrowIfNullOrEmpty(displayPath);
        ArgumentNullException.ThrowIfNull(publishers);
        ObjectDisposedException.ThrowIf(file.IsClosed, file);
        if (file.IsInvalid)
        {
            throw new ArgumentException("The file is not open.", nameof(file));
        }

        var path = Marshal.StringToCoTaskMemUni(displayPath);
        var added = false;
        try
        {
            file.DangerousAddRef(ref added);
            var fileInfo = new NativeMethods.WinTrustFileInfo
            {
                Size = (uint)sizeof(NativeMethods.WinTrustFileInfo),
                FilePath = path,
                File = file.DangerousGetHandle(),
            };
            var data = new NativeMethods.WinTrustData
            {
                Size = (uint)sizeof(NativeMethods.WinTrustData),
                UiChoice = NativeMethods.WinTrustUiNone,
                RevocationChecks = NativeMethods.WinTrustRevokeWholeChain,
                UnionChoice = NativeMethods.WinTrustChoiceFile,
                File = &fileInfo,
                StateAction = NativeMethods.WinTrustStateVerify,
                ProviderFlags = this._providerFlags,
            };
            var action = GenericVerifyV2;
            var status = NativeMethods.WinVerifyTrust(NoWindow, &action, &data);
            try
            {
                var result = status switch
                {
                    Success => MatchPublisher(data.StateData, publishers),
                    TrustNoSignature or TrustProviderUnknown or TrustSubjectFormUnknown => AuthenticodeResult.NotSigned,
                    _ => AuthenticodeResult.InvalidSignature,
                };
                return (result, status);
            }
            finally
            {
                data.StateAction = NativeMethods.WinTrustStateClose;
                _ = NativeMethods.WinVerifyTrust(NoWindow, &action, &data);
            }
        }
        finally
        {
            if (added)
            {
                file.DangerousRelease();
            }

            Marshal.FreeCoTaskMem(path);
        }
    }

    // Certificate 0 of the verified chain is the signer, certificate 1 the authority which issued it.
    private static unsafe AuthenticodeResult MatchPublisher(nint stateData, IReadOnlyList<PinnedPublisher> publishers)
    {
        var providerData = NativeMethods.WTHelperProvDataFromStateData(stateData);
        if (providerData == 0)
        {
            return AuthenticodeResult.InvalidSignature;
        }

        var signer = NativeMethods.WTHelperGetProvSignerFromChain(providerData, 0, 0, 0);
        if (signer is null)
        {
            return AuthenticodeResult.InvalidSignature;
        }

        if (signer->CertificateCount < 2)
        {
            return AuthenticodeResult.WrongPublisher;
        }

        var leaf = NativeMethods.WTHelperGetProvCertFromChain(signer, 0);
        var issuer = NativeMethods.WTHelperGetProvCertFromChain(signer, 1);
        if (leaf is null || issuer is null)
        {
            return AuthenticodeResult.InvalidSignature;
        }

        using var leafCertificate = new X509Certificate2(leaf->Context);
        using var issuerCertificate = new X509Certificate2(issuer->Context);
        var commonName = CommonName(leafCertificate);
        var thumbprint = issuerCertificate.GetCertHashString(HashAlgorithmName.SHA256);
        var isPinned = publishers.Any(publisher =>
            string.Equals(publisher.SubjectCommonName, commonName, StringComparison.Ordinal)
            && string.Equals(publisher.IssuerThumbprintSha256, thumbprint, StringComparison.OrdinalIgnoreCase));
        return isPinned ? AuthenticodeResult.Valid : AuthenticodeResult.WrongPublisher;
    }

    // Only the common name counts; a certificate with several of them matches none.
    private static string? CommonName(X509Certificate2 certificate)
    {
        var names = certificate.SubjectName.EnumerateRelativeDistinguishedNames()
            .Where(name => !name.HasMultipleElements && name.GetSingleElementType().Value == CommonNameOid)
            .Select(name => name.GetSingleElementValue())
            .ToList();
        return names.Count == 1 ? names[0] : null;
    }
}
