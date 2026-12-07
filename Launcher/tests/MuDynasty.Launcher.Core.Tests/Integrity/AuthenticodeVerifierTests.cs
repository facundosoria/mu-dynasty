// <copyright file="AuthenticodeVerifierTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Integrity;

using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Win32.SafeHandles;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.TestKit;

/// <summary>
/// Checks Authenticode with the .NET host, which carries an embedded signature of Microsoft. The tests only use
/// cached certificate data, so that they stay off the network.
/// </summary>
[TestFixture]
[Platform("Win")]
public class AuthenticodeVerifierTests
{
    private const int RevocationUnknown = unchecked((int)0x80092012);
    private const int RevocationOffline = unchecked((int)0x80092013);
    private const int RevocationFailure = unchecked((int)0x800B010E);
    private const int CertificateHeaderLength = 8;

    private static readonly AuthenticodeVerifier Offline = new(cacheOnly: true);

    /// <summary>Gets the signed program which the tests check.</summary>
    internal static string SignedProgram => Path.GetFullPath(
        Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", "dotnet.exe"));

    /// <summary>A file signed by the pinned publisher is valid.</summary>
    [Test]
    public void PinnedPublisherIsValid()
        => Assert.That(Verify(SignedProgram, [PublisherOf(SignedProgram)]), Is.EqualTo(AuthenticodeResult.Valid));

    /// <summary>One of several pinned publishers is enough, and the thumbprint has no case.</summary>
    [Test]
    public void AnyPinnedPublisherIsEnough()
    {
        var publisher = PublisherOf(SignedProgram);
        var lower = publisher with { IssuerThumbprintSha256 = publisher.IssuerThumbprintSha256.ToLowerInvariant() };

        Assert.That(
            Verify(SignedProgram, [new PinnedPublisher("Other", publisher.IssuerThumbprintSha256), lower]),
            Is.EqualTo(AuthenticodeResult.Valid));
    }

    /// <summary>The name and the issuing authority must both match.</summary>
    [Test]
    public void OtherPublisherIsRejected()
    {
        var publisher = PublisherOf(SignedProgram);

        Assert.That(
            Verify(SignedProgram, [publisher with { SubjectCommonName = "MU Dynasty" }]),
            Is.EqualTo(AuthenticodeResult.WrongPublisher));
        Assert.That(
            Verify(SignedProgram, [publisher with { IssuerThumbprintSha256 = new string('0', 64) }]),
            Is.EqualTo(AuthenticodeResult.WrongPublisher));
        Assert.That(Verify(SignedProgram, []), Is.EqualTo(AuthenticodeResult.WrongPublisher));
    }

    /// <summary>A changed copy of a signed file has an invalid signature.</summary>
    [Test]
    public void ChangedFileIsInvalid()
    {
        using var install = new TempInstall();
        var bytes = File.ReadAllBytes(SignedProgram);
        bytes[bytes.Length / 2] ^= 0xFF;
        install.WriteGameFile("changed.exe", bytes);

        Assert.That(
            Verify(install.GamePath("changed.exe"), [PublisherOf(SignedProgram)]),
            Is.EqualTo(AuthenticodeResult.InvalidSignature));
    }

    /// <summary>A program without a signature is not signed.</summary>
    [Test]
    public void UnsignedProgramIsNotSigned()
    {
        using var install = new TempInstall();
        install.WriteGameFile("unsigned.exe", File.ReadAllBytes(typeof(AuthenticodeVerifierTests).Assembly.Location));

        Assert.That(
            Verify(install.GamePath("unsigned.exe"), [PublisherOf(SignedProgram)]),
            Is.EqualTo(AuthenticodeResult.NotSigned));
    }

    /// <summary>A file which is no program is not signed.</summary>
    [Test]
    public void TextFileIsNotSigned()
    {
        using var install = new TempInstall([("text.exe", "plain text"u8.ToArray())]);

        Assert.That(
            Verify(install.GamePath("text.exe"), [PublisherOf(SignedProgram)]),
            Is.EqualTo(AuthenticodeResult.NotSigned));
    }

    /// <summary>The open handle decides what is checked, not the path.</summary>
    [Test]
    public void HandleIsCheckedAndNotThePath()
    {
        using var install = new TempInstall([("text.exe", "plain text"u8.ToArray())]);
        using var file = File.OpenHandle(install.GamePath("text.exe"));

        var result = Offline.Verify(file, SignedProgram, [PublisherOf(SignedProgram)]);

        Assert.That(result, Is.Not.EqualTo(AuthenticodeResult.Valid));
    }

    /// <summary>A handle which is not open is an error of the caller.</summary>
    [Test]
    public void ClosedHandleIsRefused()
    {
        var file = File.OpenHandle(SignedProgram);
        file.Dispose();
        using var invalid = new SafeFileHandle(-1, ownsHandle: false);

        Assert.That(() => Offline.Verify(file, SignedProgram, []), Throws.InstanceOf<ObjectDisposedException>());
        Assert.That(() => Offline.Verify(invalid, SignedProgram, []), Throws.ArgumentException);
    }

    /// <summary>The check of the launcher, which may ask the certificate authority about revocations.</summary>
    [Test]
    [Explicit("Windows may download revocation lists.")]
    [Category("Online")]
    public void PinnedPublisherIsValidWithOnlineRevocation()
    {
        using var file = File.OpenHandle(SignedProgram);

        var result = new AuthenticodeVerifier().Verify(file, SignedProgram, [PublisherOf(SignedProgram)]);

        Assert.That(result, Is.EqualTo(AuthenticodeResult.Valid));
    }

    /// <summary>Verifies with cached data only, and ignores the test if this computer lacks it.</summary>
    /// <param name="path">The file.</param>
    /// <param name="publishers">The pinned publishers.</param>
    /// <returns>The result.</returns>
    internal static AuthenticodeResult Verify(string path, IReadOnlyList<PinnedPublisher> publishers)
    {
        using var file = File.OpenHandle(path);
        var (result, status) = Offline.Check(file, path, publishers);
        if (status is RevocationUnknown or RevocationOffline or RevocationFailure)
        {
            Assert.Ignore("This computer has no cached revocation data for the certificate of the .NET host.");
        }

        return result;
    }

    /// <summary>Reads the publisher without the code under test, from the PKCS #7 block which the file carries.</summary>
    /// <param name="path">The signed file.</param>
    /// <returns>The publisher.</returns>
    internal static PinnedPublisher PublisherOf(string path)
    {
        var certificates = new X509Certificate2Collection();
#pragma warning disable SYSLIB0057 // No other API reads the certificates of a signed file.
        certificates.Import(ReadSignatureBlock(path));
        using var signer = new X509Certificate2(X509Certificate.CreateFromSignedFile(path));
#pragma warning restore SYSLIB0057
        var issuer = certificates.Single(certificate => certificate.SubjectName.RawData.SequenceEqual(signer.IssuerName.RawData));
        return new PinnedPublisher(
            signer.GetNameInfo(X509NameType.SimpleName, forIssuer: false),
            issuer.GetCertHashString(HashAlgorithmName.SHA256));
    }

    private static byte[] ReadSignatureBlock(string path)
    {
        using var reader = new PEReader(File.OpenRead(path));
        var table = reader.PEHeaders.PEHeader!.CertificateTableDirectory;

        // The only directory whose address is a position in the file. It starts with the header of WIN_CERTIFICATE.
        return File.ReadAllBytes(path)
            .AsSpan(table.RelativeVirtualAddress + CertificateHeaderLength, table.Size - CertificateHeaderLength)
            .ToArray();
    }
}
