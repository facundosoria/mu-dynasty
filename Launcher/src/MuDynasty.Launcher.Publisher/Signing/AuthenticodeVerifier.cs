// <copyright file="AuthenticodeVerifier.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Signing;

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Win32.SafeHandles;
using MuDynasty.Launcher.Core.Security;

/// <summary>Authenticode check with WinVerifyTrust. Only used when a publisher is pinned.</summary>
internal sealed class AuthenticodeVerifier : IAuthenticodeVerifier
{
    private const uint ChoiceNoUi = 2;
    private const uint ChoiceFile = 1;
    private const uint RevocationNone = 0;
    private const uint RevocationWholeChain = 1;
    private const uint CacheOnlyUrlRetrieval = 0x1000;
    private const int NoSignature = unchecked((int)0x800B0100);
    private const int UnknownSubjectForm = unchecked((int)0x800B0003);
    private const int UnknownProvider = unchecked((int)0x800B0001);

    private static readonly Guid GenericVerifyV2 = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

    private readonly bool _checkRevocation;

    /// <summary>Initializes a new instance of the <see cref="AuthenticodeVerifier"/> class.</summary>
    /// <param name="checkRevocation">
    /// Whether the revocation of the whole chain is checked. Tests pass false, which also keeps Windows offline.
    /// </param>
    public AuthenticodeVerifier(bool checkRevocation)
    {
        this._checkRevocation = checkRevocation;
    }

    /// <inheritdoc />
    public AuthenticodeResult Verify(SafeFileHandle file, string displayPath, IReadOnlyList<PinnedPublisher> publishers)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentException.ThrowIfNullOrEmpty(displayPath);
        ArgumentNullException.ThrowIfNull(publishers);
        if (!OperatingSystem.IsWindows())
        {
            throw PublisherException.Usage("Authenticode can only be checked on Windows.");
        }

        var status = this.VerifyTrust(file, displayPath);
        if (status is NoSignature or UnknownSubjectForm or UnknownProvider)
        {
            return AuthenticodeResult.NotSigned;
        }

        if (status != 0)
        {
            return AuthenticodeResult.InvalidSignature;
        }

        return IsPinned(displayPath, publishers) ? AuthenticodeResult.Valid : AuthenticodeResult.WrongPublisher;
    }

    private static bool IsPinned(string path, IReadOnlyList<PinnedPublisher> publishers)
    {
        // The only API which reads the signer of a signed program; X509CertificateLoader does not.
#pragma warning disable SYSLIB0057
        using var signer = new X509Certificate2(X509Certificate.CreateFromSignedFile(path));
#pragma warning restore SYSLIB0057
        using var chain = new X509Chain();
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.DisableCertificateDownloads = true;
        chain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllFlags;
        chain.Build(signer);
        if (chain.ChainElements.Count < 2)
        {
            return false;
        }

        var name = signer.GetNameInfo(X509NameType.SimpleName, forIssuer: false);
        var issuer = Convert.ToHexString(SHA256.HashData(chain.ChainElements[1].Certificate.RawData));
        return publishers.Any(publisher =>
            string.Equals(publisher.SubjectCommonName, name, StringComparison.Ordinal)
            && string.Equals(publisher.IssuerThumbprintSha256, issuer, StringComparison.OrdinalIgnoreCase));
    }

    [DllImport("wintrust.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int WinVerifyTrust(nint window, in Guid action, ref TrustData data);

    [SupportedOSPlatform("windows")]
    private int VerifyTrust(SafeFileHandle file, string path)
    {
        var added = false;
        var pathPointer = Marshal.StringToHGlobalUni(path);
        var filePointer = Marshal.AllocHGlobal(Marshal.SizeOf<FileInformation>());
        try
        {
            file.DangerousAddRef(ref added);
            var information = new FileInformation
            {
                Size = (uint)Marshal.SizeOf<FileInformation>(),
                FilePath = pathPointer,
                File = file.DangerousGetHandle(),
            };
            Marshal.StructureToPtr(information, filePointer, fDeleteOld: false);
            var data = new TrustData
            {
                Size = (uint)Marshal.SizeOf<TrustData>(),
                UiChoice = ChoiceNoUi,
                RevocationChecks = this._checkRevocation ? RevocationWholeChain : RevocationNone,
                UnionChoice = ChoiceFile,
                File = filePointer,
                ProviderFlags = this._checkRevocation ? 0 : CacheOnlyUrlRetrieval,
            };
            return WinVerifyTrust(nint.Zero, in GenericVerifyV2, ref data);
        }
        finally
        {
            if (added)
            {
                file.DangerousRelease();
            }

            Marshal.FreeHGlobal(filePointer);
            Marshal.FreeHGlobal(pathPointer);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileInformation
    {
        public uint Size;
        public nint FilePath;
        public nint File;
        public nint KnownSubject;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TrustData
    {
        public uint Size;
        public nint PolicyCallbackData;
        public nint SipClientData;
        public uint UiChoice;
        public uint RevocationChecks;
        public uint UnionChoice;
        public nint File;
        public uint StateAction;
        public nint StateData;
        public nint UrlReference;
        public uint ProviderFlags;
        public uint UiContext;
        public nint SignatureSettings;
    }
}
