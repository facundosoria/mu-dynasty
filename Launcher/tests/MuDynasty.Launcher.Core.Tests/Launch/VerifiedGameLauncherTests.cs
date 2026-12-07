// <copyright file="VerifiedGameLauncherTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Launch;

using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Win32.SafeHandles;
using Moq;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Tests.Integrity;
using MuDynasty.Launcher.TestKit;

/// <summary>Only verified executables start, with a clean environment, and stay locked while they load.</summary>
[TestFixture]
[Category("Slow")]
public class VerifiedGameLauncherTests
{
    private static readonly PinnedPublisher Publisher = new("MU Dynasty", new string('a', 64));

    /// <summary>The game starts in its folder, by its absolute path, without arguments and MU_ variables.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StartsTheGameInItsFolderWithoutClientVariablesAsync()
    {
        using var install = new TempInstall();
        var manifest = Install(install, new ManifestBuilder().AddFakeGame());
        FakeGame.Control(install.Layout.GameDirectory, exitCode: 7);
        Environment.SetEnvironmentVariable("MU_USER_FOLDER", "elsewhere");
        Environment.SetEnvironmentVariable("mu_config_path", "elsewhere");
        Environment.SetEnvironmentVariable("FAKEGAME_KEPT", "yes");
        try
        {
            var session = await Launcher().LaunchAsync(manifest, install.Layout, CancellationToken.None).ConfigureAwait(false);
            var report = await FakeGame.ReportAsync(install.Layout.GameDirectory).ConfigureAwait(false);

            Assert.That(await session.Exited.ConfigureAwait(false), Is.EqualTo(7));
            Assert.That(report, Is.EquivalentTo(new[] { "cwd=" + install.Layout.GameDirectory, "env=FAKEGAME_KEPT=yes" }));
            Assert.That(session.ProcessId, Is.Positive);
            Assert.That(session.StartedAt, Is.EqualTo(TimeProvider.System.GetUtcNow()).Within(TimeSpan.FromMinutes(1)));
            await FakeGame.RemoveAsync(install.Layout.GameDirectory).ConfigureAwait(false);
        }
        finally
        {
            Environment.SetEnvironmentVariable("MU_USER_FOLDER", null);
            Environment.SetEnvironmentVariable("mu_config_path", null);
            Environment.SetEnvironmentVariable("FAKEGAME_KEPT", null);
        }
    }

    /// <summary>A changed or missing executable starts nothing.</summary>
    /// <param name="path">The executable.</param>
    /// <param name="delete">Whether it is deleted instead of changed.</param>
    /// <returns>The task.</returns>
    [TestCase("Main.exe", false)]
    [TestCase("FakeGame.dll", false)]
    [TestCase("FakeGame.dll", true)]
    public async Task AChangedExecutableStartsNothingAsync(string path, bool delete)
    {
        using var install = new TempInstall();
        var manifest = Install(install, new ManifestBuilder().AddFakeGame());
        if (delete)
        {
            File.Delete(install.GamePath(path));
        }
        else
        {
            await File.AppendAllTextAsync(install.GamePath(path), "x").ConfigureAwait(false);
        }

        var exception = Assert.ThrowsAsync<ExecutableMismatchException>(
            async () => await Launcher().LaunchAsync(manifest, install.Layout, CancellationToken.None).ConfigureAwait(false));

        Assert.That(exception!.Path.Value, Is.EqualTo(path));
        Assert.That(File.Exists(install.GamePath(FakeGame.ReportFile)), Is.False);

        // Nothing stays locked.
        Assert.That(() => File.Delete(install.GamePath("Main.exe")), Throws.Nothing);
    }

    /// <summary>With a pinned publisher, a file with the right hash but a wrong signature does not start.</summary>
    /// <param name="result">The answer of the verifier.</param>
    [TestCase(AuthenticodeResult.WrongPublisher)]
    [TestCase(AuthenticodeResult.NotSigned)]
    [TestCase(AuthenticodeResult.InvalidSignature)]
    public void AWrongSignatureStartsNothing(AuthenticodeResult result)
    {
        using var install = new TempInstall();
        var manifest = Install(install, new ManifestBuilder().AddFakeGame());
        var verifier = new Mock<IAuthenticodeVerifier>();
        verifier.Setup(mock => mock.Verify(It.IsAny<SafeFileHandle>(), It.IsAny<string>(), It.IsAny<IReadOnlyList<PinnedPublisher>>()))
            .Returns(result);

        Assert.ThrowsAsync<ExecutableMismatchException>(
            async () => await Launcher(verifier.Object, [Publisher]).LaunchAsync(manifest, install.Layout, CancellationToken.None)
                .ConfigureAwait(false));
        Assert.That(File.Exists(install.GamePath(FakeGame.ReportFile)), Is.False);
    }

    /// <summary>The verifier gets the very handle which was hashed, which nobody else can write through.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TheVerifierGetsTheHashedHandleAsync()
    {
        using var install = new TempInstall();
        var manifest = Install(install, new ManifestBuilder().AddFakeGame());
        var hashed = new List<SafeFileHandle>();
        var verified = new List<SafeFileHandle>();
        var real = new FileHasher();
        var hasher = new Mock<IFileHasher>();
        hasher.Setup(mock => mock.HashStreamAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Returns((Stream stream, CancellationToken token) =>
            {
                hashed.Add(((FileStream)stream).SafeFileHandle);
                return real.HashStreamAsync(stream, token);
            });
        var verifier = new Mock<IAuthenticodeVerifier>();
        verifier.Setup(mock => mock.Verify(It.IsAny<SafeFileHandle>(), It.IsAny<string>(), It.IsAny<IReadOnlyList<PinnedPublisher>>()))
            .Returns((SafeFileHandle handle, string path, IReadOnlyList<PinnedPublisher> _) =>
            {
                Assert.That(handle.IsClosed, Is.False);
                Assert.That(() => File.OpenWrite(path), Throws.InstanceOf<IOException>(), path);
                verified.Add(handle);
                return AuthenticodeResult.Valid;
            });

        var session = await Launcher(verifier.Object, [Publisher], hasher.Object)
            .LaunchAsync(manifest, install.Layout, CancellationToken.None).ConfigureAwait(false);
        await session.Exited.ConfigureAwait(false);

        Assert.That(verified, Has.Count.EqualTo(2));
        Assert.That(verified.Zip(hashed).All(pair => ReferenceEquals(pair.First, pair.Second)), Is.True);
        await FakeGame.RemoveAsync(install.Layout.GameDirectory).ConfigureAwait(false);
    }

    /// <summary>
    /// With the real verifier, a program signed by the pinned publisher starts through the handle which the launcher
    /// opens. The program is the .NET host, signed by Microsoft; alone in a folder it ends at once with an error.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    [Platform("Win")]
    public async Task AProgramOfThePinnedPublisherStartsAsync()
    {
        using var install = new TempInstall();
        var (manifest, publisher) = InstallSignedProgram(install);

        var session = await Launcher(new AuthenticodeVerifier(cacheOnly: true), [publisher])
            .LaunchAsync(manifest, install.Layout, CancellationToken.None).ConfigureAwait(false);

        Assert.That(session.ProcessId, Is.Positive);
        await session.Exited.ConfigureAwait(false);
        await FakeGame.RemoveAsync(install.Layout.GameDirectory).ConfigureAwait(false);
    }

    /// <summary>With the real verifier, a program of another publisher than the pinned one does not start.</summary>
    [Test]
    [Platform("Win")]
    public void AProgramOfAnotherPublisherStartsNothing()
    {
        using var install = new TempInstall();
        var (manifest, publisher) = InstallSignedProgram(install);
        var other = publisher with { SubjectCommonName = "MU Dynasty" };

        Assert.ThrowsAsync<ExecutableMismatchException>(
            async () => await Launcher(new AuthenticodeVerifier(cacheOnly: true), [other])
                .LaunchAsync(manifest, install.Layout, CancellationToken.None).ConfigureAwait(false));
    }

    /// <summary>Without a pinned publisher no code signature is asked for.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task WithoutAPinnedPublisherNoSignatureIsRequiredAsync()
    {
        using var install = new TempInstall();
        var manifest = Install(install, new ManifestBuilder().AddFakeGame());
        var verifier = new Mock<IAuthenticodeVerifier>(MockBehavior.Strict);

        var session = await Launcher(verifier.Object).LaunchAsync(manifest, install.Layout, CancellationToken.None)
            .ConfigureAwait(false);

        Assert.That(await session.Exited.ConfigureAwait(false), Is.Zero);
        await FakeGame.RemoveAsync(install.Layout.GameDirectory).ConfigureAwait(false);
    }

    /// <summary>The executables stay locked while the game runs without a window, until the limit passed.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TheExecutablesStayLockedUntilTheLimitAsync()
    {
        using var install = new TempInstall();
        var manifest = Install(install, new ManifestBuilder().AddFakeGame().AddFile("extra.dll", [1, 2, 3], FileKind.Executable));
        FakeGame.Control(install.Layout.GameDirectory, waitMilliseconds: 5000);
        var library = install.GamePath("extra.dll");

        var session = await Launcher(holdLimit: TimeSpan.FromSeconds(1.5))
            .LaunchAsync(manifest, install.Layout, CancellationToken.None).ConfigureAwait(false);

        Assert.That(() => File.Delete(library), Throws.InstanceOf<IOException>(), "locked right after the start");
        await WaitUntilWritableAsync(library).ConfigureAwait(false);
        Assert.That(session.Exited.IsCompleted, Is.False, "released while the game still runs");
        await session.Exited.ConfigureAwait(false);
        await FakeGame.RemoveAsync(install.Layout.GameDirectory).ConfigureAwait(false);
    }

    /// <summary>The main window of the game releases the executables at once.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TheMainWindowReleasesTheExecutablesAsync()
    {
        using var install = new TempInstall();
        var manifest = Install(install, new ManifestBuilder().AddFakeGame().AddFile("extra.dll", [1, 2, 3], FileKind.Executable));
        FakeGame.Control(install.Layout.GameDirectory, waitMilliseconds: 4000);
        var window = false;
        var launcher = Launcher(holdLimit: TimeSpan.FromMinutes(1), hasMainWindow: _ => Volatile.Read(ref window));

        var session = await launcher.LaunchAsync(manifest, install.Layout, CancellationToken.None).ConfigureAwait(false);
        Assert.That(() => File.Delete(install.GamePath("extra.dll")), Throws.InstanceOf<IOException>());
        Volatile.Write(ref window, true);
        await WaitUntilWritableAsync(install.GamePath("extra.dll")).ConfigureAwait(false);

        Assert.That(session.Exited.IsCompleted, Is.False);
        await session.Exited.ConfigureAwait(false);
        await FakeGame.RemoveAsync(install.Layout.GameDirectory).ConfigureAwait(false);
    }

    /// <summary>
    /// A library which is planted while the executables are verified, after any earlier inspection, starts nothing.
    /// </summary>
    [Test]
    public void ALibraryPlantedBeforeTheStartStartsNothing()
    {
        using var install = new TempInstall();
        var manifest = Install(install, new ManifestBuilder().AddFakeGame());
        var real = new FileHasher();
        var hasher = new Mock<IFileHasher>();
        hasher.Setup(mock => mock.HashStreamAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Returns((Stream stream, CancellationToken token) =>
            {
                install.WriteGameFile("dinput8.dll", "MZ planted late"u8.ToArray());
                return real.HashStreamAsync(stream, token);
            });

        var exception = Assert.ThrowsAsync<ExtraFilesBlockedException>(
            async () => await Launcher(hasher: hasher.Object).LaunchAsync(manifest, install.Layout, CancellationToken.None)
                .ConfigureAwait(false));

        Assert.That(exception!.Findings.Select(finding => finding.RelativePath), Has.Member("dinput8.dll"));
        Assert.That(File.Exists(install.GamePath(FakeGame.ReportFile)), Is.False);

        // Nothing stays locked.
        Assert.That(() => File.Delete(install.GamePath("Main.exe")), Throws.Nothing);
    }

    /// <summary>The folder is inspected while the executables are locked; a warning does not stop the game.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task InspectsWithTheExecutablesLockedAsync()
    {
        using var install = new TempInstall();
        var manifest = Install(install, new ManifestBuilder().AddFakeGame());
        var inspections = 0;
        var inspector = new Mock<IExtraFileInspector>();
        inspector.Setup(mock => mock.InspectAsync(install.Layout, manifest, It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                inspections++;
                Assert.That(() => File.Delete(install.GamePath("Main.exe")), Throws.InstanceOf<IOException>());
                return ValueTask.FromResult<IReadOnlyList<ExtraFileFinding>>(
                    [new ExtraFileFinding("notes.txt", ExtraFileAction.Warn, ExtraFileReason.Unknown)]);
            });

        var session = await Launcher(inspector: inspector.Object)
            .LaunchAsync(manifest, install.Layout, CancellationToken.None).ConfigureAwait(false);

        Assert.That(await session.Exited.ConfigureAwait(false), Is.Zero);
        Assert.That(inspections, Is.EqualTo(1));
        await FakeGame.RemoveAsync(install.Layout.GameDirectory).ConfigureAwait(false);
    }

    private static async Task WaitUntilWritableAsync(string path)
    {
        var watch = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                await File.OpenWrite(path).DisposeAsync().ConfigureAwait(false);
                return;
            }
            catch (IOException) when (watch.Elapsed < TimeSpan.FromSeconds(20))
            {
                await Task.Delay(20).ConfigureAwait(false);
            }
        }
    }

    // Installs the signed .NET host as the game; ignores the test if this computer cannot verify it offline.
    private static (VerifiedManifest Manifest, PinnedPublisher Publisher) InstallSignedProgram(TempInstall install)
    {
        var program = AuthenticodeVerifierTests.SignedProgram;
        var publisher = AuthenticodeVerifierTests.PublisherOf(program);
        Assert.That(AuthenticodeVerifierTests.Verify(program, [publisher]), Is.EqualTo(AuthenticodeResult.Valid));
        var builder = new ManifestBuilder().ClearFiles().AddFile("Main.exe", File.ReadAllBytes(program), FileKind.Executable);
        return (Install(install, builder), publisher);
    }

    private static VerifiedManifest Install(TempInstall install, ManifestBuilder builder)
    {
        foreach (var file in builder.Files)
        {
            install.WriteGameFile(file.Path, file.Content.ToArray());
        }

        return builder.BuildVerified();
    }

    private static VerifiedGameLauncher Launcher(
        IAuthenticodeVerifier? verifier = null,
        IReadOnlyList<PinnedPublisher>? publishers = null,
        IFileHasher? hasher = null,
        TimeSpan? holdLimit = null,
        Func<Process, bool>? hasMainWindow = null,
        IExtraFileInspector? inspector = null)
    {
        var options = new LauncherCoreOptions(
            new LauncherEndpoints([], null, new HashSet<string>(), false),
            new TransferOptions(),
            new LauncherLimits(),
            ManifestChannel.Stable,
            "unused",
            0,
            new Version(0, 1, 0),
            [],
            0,
            publishers ?? []);
        return new VerifiedGameLauncher(
            hasher ?? new FileHasher(),
            verifier ?? Mock.Of<IAuthenticodeVerifier>(MockBehavior.Strict),
            options,
            TimeProvider.System,
            NullLogger<VerifiedGameLauncher>.Instance,
            inspector)
        {
            HoldLimit = holdLimit ?? TimeSpan.FromSeconds(2),
            HasMainWindow = hasMainWindow ?? (_ => false),
        };
    }
}
