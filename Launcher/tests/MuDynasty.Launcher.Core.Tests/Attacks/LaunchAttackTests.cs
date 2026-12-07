// <copyright file="LaunchAttackTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Attacks;

using System.Diagnostics;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Win32.SafeHandles;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Tests.Launch;
using MuDynasty.Launcher.TestKit;

/// <summary>A8, A16 and A23: replacing a program between its check and its start, and programs nobody signed.</summary>
[TestFixture]
[Category("Attack")]
[Category("Slow")]
[Platform("Win")]
public class LaunchAttackTests
{
    private const string Library = "FakeGame.dll";
    private const int RevocationUnknown = unchecked((int)0x80092012);
    private const int RevocationOffline = unchecked((int)0x80092013);
    private const int RevocationFailure = unchecked((int)0x800B010E);
    private const int CertificateHeaderLength = 8;

    // The .NET host carries an embedded signature of Microsoft.
    private static string SignedProgram => Path.GetFullPath(
        Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", "dotnet.exe"));

    /// <summary>A8: while the launcher verifies, a verified program cannot be written, renamed or deleted.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A8NothingReplacesAVerifiedProgramBeforeTheStartAsync()
    {
        using var install = new TempInstall();
        var manifest = Install(install);
        var attempts = new List<string>();
        var hasher = new HookedHasher(verified =>
        {
            // The second program is verified now; the first one has been waiting for the attacker.
            if (verified == 2)
            {
                attempts.AddRange(Tamper(install, "Main.exe"));
                attempts.AddRange(Tamper(install, Library));
            }
        });

        var session = await Launcher(hasher).LaunchAsync(manifest, install.Layout, CancellationToken.None).ConfigureAwait(false);
        var report = await FakeGame.ReportAsync(install.Layout.GameDirectory).ConfigureAwait(false);
        await session.Exited.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(attempts, Is.Empty, "ways in which the verified programs could be changed");
            Assert.That(report, Has.Some.StartsWith("cwd="), "the verified game ran");
        });
        await FakeGame.RemoveAsync(install.Layout.GameDirectory).ConfigureAwait(false);
    }

    /// <summary>A8: a program which somebody holds open for writing is not started.</summary>
    /// <param name="path">The program.</param>
    [TestCase("Main.exe")]
    [TestCase(Library)]
    public void A8AProgramHeldOpenForWritingIsNotStarted(string path)
    {
        using var install = new TempInstall();
        var manifest = Install(install);
        using var writer = new FileStream(install.GamePath(path), FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);

        Assert.ThrowsAsync<IOException>(async () => await Launcher(new FileHasher())
            .LaunchAsync(manifest, install.Layout, CancellationToken.None).ConfigureAwait(false));
        Assert.That(File.Exists(install.GamePath(FakeGame.ReportFile)), Is.False);
    }

    /// <summary>A23: while the game loads, its libraries cannot be changed.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A23NothingReplacesALibraryWhileTheGameLoadsAsync()
    {
        using var install = new TempInstall();
        var manifest = Install(install);
        FakeGame.Control(install.Layout.GameDirectory, waitMilliseconds: 60_000);

        var session = await Launcher(new FileHasher()).LaunchAsync(manifest, install.Layout, CancellationToken.None).ConfigureAwait(false);
        using var game = Process.GetProcessById(session.ProcessId);
        try
        {
            await FakeGame.ReportAsync(install.Layout.GameDirectory).ConfigureAwait(false);
            var attempts = Tamper(install, Library).Concat(Tamper(install, "Main.exe")).ToList();

            Assert.That(attempts, Is.Empty);
        }
        finally
        {
            game.Kill();
        }

        await session.Exited.ConfigureAwait(false);
        await FakeGame.RemoveAsync(install.Layout.GameDirectory).ConfigureAwait(false);
    }

    /// <summary>
    /// A8 and A23 through a writable memory mapping: the attacker maps the library and closes the file before the
    /// launcher opens it, to change it after the check. Windows counts the writable view like an open writer, so the
    /// launcher cannot lock the file and does not start it.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A8AWritableMappingMadeBeforeTheCheckCannotChangeWhatRunsAsync()
    {
        using var install = new TempInstall();
        var manifest = Install(install);
        var library = install.GamePath(Library);
        var content = await File.ReadAllBytesAsync(library).ConfigureAwait(false);

        // The text which the fake game writes into its report.
        var offset = content.AsSpan().IndexOf(MemoryMarshal.AsBytes("cwd=".AsSpan()));
        Assert.That(offset, Is.Positive, "the text of the report in the library");

        using var mapping = WritableView.Of(library);
        var hasher = new HookedHasher(verified =>
        {
            if (verified == 2)
            {
                mapping.Write(offset, MemoryMarshal.AsBytes("pwn=".AsSpan()).ToArray());
            }
        });

        string[] report = [];
        try
        {
            var session = await Launcher(hasher).LaunchAsync(manifest, install.Layout, CancellationToken.None).ConfigureAwait(false);
            report = await FakeGame.ReportAsync(install.Layout.GameDirectory).ConfigureAwait(false);
            await session.Exited.ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or ExecutableMismatchException)
        {
            // Refusing to start it is the right answer.
        }

        mapping.Dispose();
        await FakeGame.RemoveAsync(install.Layout.GameDirectory).ConfigureAwait(false);
        Assert.That(report, Has.None.StartsWith("pwn="), "the game ran code which was never verified");
    }

    /// <summary>A16: with a pinned publisher, a program with the right hash but no signature does not start.</summary>
    [Test]
    public void A16AnUnsignedProgramDoesNotStartWhenAPublisherIsPinned()
    {
        using var install = new TempInstall();
        var manifest = Install(install);
        var publisher = new PinnedPublisher("MU Dynasty Test", new string('a', 64));

        var exception = Assert.ThrowsAsync<ExecutableMismatchException>(async () =>
            await Launcher(new FileHasher(), publisher).LaunchAsync(manifest, install.Layout, CancellationToken.None).ConfigureAwait(false));

        Assert.That(exception!.Path.Value, Is.EqualTo("Main.exe"));
        Assert.That(File.Exists(install.GamePath(FakeGame.ReportFile)), Is.False);
    }

    /// <summary>
    /// A16: the verifier accepts a signed program only for its own publisher, not for one which differs in the name or
    /// in the authority. It asks the verifier itself, through a handle for synchronous access.
    /// </summary>
    /// <param name="otherName">Whether the pinned publisher differs in its name, otherwise in its authority.</param>
    [TestCase(true)]
    [TestCase(false)]
    public void A16TheVerifierRefusesAnotherPublisher(bool otherName)
    {
        var verifier = RequireCachedRevocation();
        using var file = File.OpenHandle(SignedProgram);

        Assert.Multiple(() =>
        {
            Assert.That(
                verifier.Verify(file, SignedProgram, [PublisherOf(SignedProgram)]),
                Is.EqualTo(AuthenticodeResult.Valid),
                "the control: its own publisher");
            Assert.That(
                verifier.Verify(file, SignedProgram, [OtherPublisher(otherName)]),
                Is.EqualTo(AuthenticodeResult.WrongPublisher));
        });
    }

    /// <summary>
    /// The control of the next test: the same signed program starts when its own publisher is pinned, so a refusal
    /// there can only be about the publisher. The launcher has to open the programs for synchronous access:
    /// WinVerifyTrust calls every signature invalid through an asynchronous handle.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A16AProgramOfThePinnedPublisherStartsAsync()
    {
        using var install = new TempInstall();
        var manifest = InstallSignedProgram(install);
        var verifier = new RecordingVerifier(RequireCachedRevocation());

        var session = await Launcher(new FileHasher(), verifier, PublisherOf(SignedProgram))
            .LaunchAsync(manifest, install.Layout, CancellationToken.None).ConfigureAwait(false);

        // A copy of the .NET host under another name ends by itself at once.
        await session.Exited.ConfigureAwait(false);
        Assert.That(verifier.Results, Is.EqualTo(new[] { AuthenticodeResult.Valid }));
    }

    /// <summary>A16: neither does a program which another publisher signed, by its name or by its authority.</summary>
    /// <param name="otherName">Whether the pinned publisher differs in its name, otherwise in its authority.</param>
    [TestCase(true)]
    [TestCase(false)]
    public void A16AProgramOfAnotherPublisherDoesNotStart(bool otherName)
    {
        using var install = new TempInstall();
        var manifest = InstallSignedProgram(install);
        var verifier = new RecordingVerifier(RequireCachedRevocation());
        var pinned = OtherPublisher(otherName);

        var exception = Assert.ThrowsAsync<ExecutableMismatchException>(async () =>
        {
            var session = await Launcher(new FileHasher(), verifier, pinned)
                .LaunchAsync(manifest, install.Layout, CancellationToken.None).ConfigureAwait(false);

            // It started: wait for its end, so that the folder can be removed.
            await session.Exited.ConfigureAwait(false);
        });

        Assert.Multiple(() =>
        {
            Assert.That(exception!.Path.Value, Is.EqualTo("Main.exe"));
            Assert.That(verifier.Results, Is.EqualTo(new[] { AuthenticodeResult.WrongPublisher }));
        });
    }

    private static VerifiedManifest Install(TempInstall install)
    {
        var builder = new ManifestBuilder().AddFakeGame();
        foreach (var file in builder.Files)
        {
            install.WriteGameFile(file.Path, file.Content.ToArray());
        }

        return builder.BuildVerified();
    }

    // The publisher of the signed program with one of its two properties changed.
    private static PinnedPublisher OtherPublisher(bool otherName)
    {
        var real = PublisherOf(SignedProgram);
        return otherName
            ? real with { SubjectCommonName = "MU Dynasty Test" }
            : real with { IssuerThumbprintSha256 = new string('a', 64) };
    }

    private static VerifiedManifest InstallSignedProgram(TempInstall install)
    {
        var signed = File.ReadAllBytes(SignedProgram);
        var builder = new ManifestBuilder().ClearFiles().AddFile("Main.exe", signed, FileKind.Executable);
        install.WriteGameFile("Main.exe", signed);
        return builder.BuildVerified();
    }

    // The real verifier without the network. Without cached revocation data every signature is refused, which
    // would say nothing about the publisher.
    private static AuthenticodeVerifier RequireCachedRevocation()
    {
        var verifier = new AuthenticodeVerifier(cacheOnly: true);
        using var file = File.OpenHandle(SignedProgram);
        var (_, status) = verifier.Check(file, SignedProgram, [PublisherOf(SignedProgram)]);
        if (status is RevocationUnknown or RevocationOffline or RevocationFailure)
        {
            Assert.Ignore("This computer has no cached revocation data for the certificate of the .NET host.");
        }

        return verifier;
    }

    // Read without the code under test, from the PKCS #7 block which the file carries.
    private static PinnedPublisher PublisherOf(string path)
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

    private static VerifiedGameLauncher Launcher(IFileHasher hasher, params PinnedPublisher[] publishers)
        => Launcher(hasher, new AuthenticodeVerifier(cacheOnly: true), publishers);

    private static VerifiedGameLauncher Launcher(
        IFileHasher hasher, IAuthenticodeVerifier verifier, params PinnedPublisher[] publishers)
    {
        var options = new LauncherCoreOptions(
            new LauncherEndpoints([], null, new HashSet<string>(), AllowLoopbackHttp: false),
            new TransferOptions(),
            new LauncherLimits(),
            ManifestChannel.Stable,
            Path.GetTempPath(),
            0,
            new Version(0, 1, 0),
            [],
            0,
            publishers);
        return new VerifiedGameLauncher(
            hasher,
            verifier,
            options,
            TimeProvider.System,
            NullLogger<VerifiedGameLauncher>.Instance);
    }

    // Tries every way to get other content under the name of a program, and returns those which worked.
    private static List<string> Tamper(TempInstall install, string path)
    {
        var full = install.GamePath(path);
        var evil = Path.Combine(install.Root, "evil.bin");
        File.WriteAllText(evil, "evil");
        (string Name, Action Attack)[] attacks =
        [
            ("write", () => new FileStream(full, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete).Dispose()),
            ("delete", () => File.Delete(full)),
            ("rename", () => File.Move(full, full + ".old")),
            ("overwrite", () => File.Move(evil, full, overwrite: true)),
            ("replace", () => File.Replace(evil, full, null)),
            ("rename the game folder", () => Directory.Move(install.Layout.GameDirectory, install.Layout.GameDirectory + ".old")),
            ("rename the installation", () => Directory.Move(install.Layout.Root, install.Layout.Root + ".old")),
        ];
        var worked = new List<string>();
        foreach (var (name, attack) in attacks)
        {
            try
            {
                attack();
                worked.Add($"{name} {path}");
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Windows refused it.
            }
        }

        return worked;
    }

    /// <summary>A writable view of a file whose handle is closed again, so that no sharing mode sees it.</summary>
    private sealed class WritableView : IDisposable
    {
        private const uint PageReadWrite = 0x04;
        private const uint MapWrite = 0x02;

        private nint _view;

        private WritableView(nint view)
        {
            this._view = view;
        }

        public static WritableView Of(string path)
        {
            using var file = File.OpenHandle(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
            var mapping = CreateFileMapping(file, 0, PageReadWrite, 0, 0, 0);
            Assert.That(mapping, Is.Not.Zero, "the mapping of the library");
            var view = MapViewOfFile(mapping, MapWrite, 0, 0, 0);
            Assert.That(view, Is.Not.Zero, "the view of the library");

            // The view keeps the mapping alive by itself.
            Assert.That(CloseHandle(mapping), Is.True);
            return new WritableView(view);
        }

        public void Write(int offset, byte[] bytes) => Marshal.Copy(bytes, 0, this._view + offset, bytes.Length);

        public void Dispose()
        {
            if (this._view != 0)
            {
                UnmapViewOfFile(this._view);
                this._view = 0;
            }
        }

        [DllImport("kernel32.dll", EntryPoint = "CreateFileMappingW", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern nint CreateFileMapping(
            SafeFileHandle file, nint attributes, uint protection, uint sizeHigh, uint sizeLow, nint name);

        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern nint MapViewOfFile(nint mapping, uint access, uint offsetHigh, uint offsetLow, nint bytes);

        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnmapViewOfFile(nint view);

        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(nint handle);
    }

    /// <summary>A verifier which keeps what the real one answered.</summary>
    private sealed class RecordingVerifier(IAuthenticodeVerifier inner) : IAuthenticodeVerifier
    {
        public List<AuthenticodeResult> Results { get; } = [];

        public AuthenticodeResult Verify(SafeFileHandle file, string displayPath, IReadOnlyList<PinnedPublisher> publishers)
        {
            var result = inner.Verify(file, displayPath, publishers);
            this.Results.Add(result);
            return result;
        }
    }

    /// <summary>The real hasher, with a moment for the attacker after each verified program.</summary>
    private sealed class HookedHasher(Action<int> afterStream) : IFileHasher
    {
        private readonly FileHasher _inner = new();
        private int _streams;

        public ValueTask<Sha256Hash> HashFileAsync(string fullPath, CancellationToken cancellationToken)
            => this._inner.HashFileAsync(fullPath, cancellationToken);

        public async ValueTask<Sha256Hash> HashStreamAsync(Stream stream, CancellationToken cancellationToken)
        {
            var hash = await this._inner.HashStreamAsync(stream, cancellationToken).ConfigureAwait(false);
            afterStream(Interlocked.Increment(ref this._streams));
            return hash;
        }
    }
}
