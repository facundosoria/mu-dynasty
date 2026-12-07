// <copyright file="VelopackLauncherUpdaterTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Updates;

using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using Microsoft.Win32.SafeHandles;
using Moq;
using MuDynasty.Launcher.App.Updates;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.SelfUpdate;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;

/// <summary>The self update with the real updater of Velopack on a local feed; only the restart is recorded.</summary>
[TestFixture]
[SuppressMessage("Design", "CA1001", Justification = "The tear down disposes the feed.")]
public class VelopackLauncherUpdaterTests
{
    private const string Installed = "1.0.0";
    private const string Next = "1.0.1";

    private static readonly PinnedPublisher Publisher = new("MU Dynasty Test", new string('0', 64));

    private LocalFeed _feed = null!;
    private RecordingLogger _log = null!;
    private List<IReadOnlyList<string>> _restarts = null!;
    private List<IBandwidthLimiter?> _limiters = null!;
    private IBandwidthLimiter _limiter = null!;

    /// <summary>Creates an empty feed.</summary>
    [SetUp]
    public void SetUp()
    {
        this._feed = new LocalFeed();
        this._log = new RecordingLogger();
        this._restarts = [];
        this._limiters = [];
        this._limiter = Mock.Of<IBandwidthLimiter>();
    }

    /// <summary>Removes it.</summary>
    [TearDown]
    public void TearDown() => this._feed.Dispose();

    /// <summary>The release of the manifest is downloaded and applied, and the command line goes on.</summary>
    [Test]
    public async Task ANewVersionWithTheHashOfTheManifestIsAppliedAsync()
    {
        var package = LocalFeed.LauncherPackage();
        this._feed.Publish(Next, package);

        var status = await this.UpdateAsync(Manifest(Next, package), arguments: ["--veloapp-firstrun", "--dev-server", "x"]).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Restarting));
            Assert.That(this._restarts.Single(), Is.EqualTo(new[] { "--dev-server", "x" }));
            Assert.That(this._feed.DownloadedFiles(), Is.EqualTo(new[] { $"{LocalFeed.AppId}-{Next}-full.nupkg" }));
        });
    }

    /// <summary>A feed with another package than the manifest changes nothing, and the log says so.</summary>
    [Test]
    public async Task AnotherPackageHashIsNotAppliedAndIsLoggedAsync()
    {
        this._feed.Publish(Next, LocalFeed.LauncherPackage("evil"));

        var status = await this.UpdateAsync(Manifest(Next, LocalFeed.LauncherPackage())).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Rejected));
            Assert.That(this._restarts, Is.Empty);
            Assert.That(this._feed.DownloadedFiles(), Is.Empty);
            Assert.That(this._log.Warnings, Has.Some.Contains(nameof(LauncherUpdateDecision.RejectedHashMismatch)));
        });
    }

    /// <summary>A feed which announces the right hash and delivers other bytes is refused after the download.</summary>
    [Test]
    public async Task OtherBytesBehindTheRightHashAreNotAppliedAsync()
    {
        var published = LocalFeed.LauncherPackage();
        var evil = LocalFeed.LauncherPackage("evil launch!");
        this._feed.Publish(Next, evil, announced: published);

        var status = await this.UpdateAsync(Manifest(Next, published)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Rejected));
            Assert.That(this._restarts, Is.Empty);
            Assert.That(this._feed.DownloadedFiles(), Has.None.EndsWith(".nupkg"));
            Assert.That(this._log.Warnings, Is.Not.Empty);
        });
    }

    /// <summary>A file which already lies among the packages is not trusted.</summary>
    [Test]
    public async Task APackageWhichWasAlreadyThereIsDownloadedAgainAsync()
    {
        var package = LocalFeed.LauncherPackage();
        this._feed.Publish(Next, package);
        var planted = Path.Combine(this._feed.PackagesFolder, $"{LocalFeed.AppId}-{Next}-full.nupkg");
        await File.WriteAllBytesAsync(planted, LocalFeed.LauncherPackage("planted")).ConfigureAwait(false);

        var status = await this.UpdateAsync(Manifest(Next, package)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Restarting));
            Assert.That(File.ReadAllBytes(planted), Is.EqualTo(package));
        });
    }

    /// <summary>A feed cannot choose where the package is written.</summary>
    /// <param name="fileName">The announced file name.</param>
    [TestCase(@"..\..\escaped-full.nupkg")]
    [TestCase("../escaped-full.nupkg")]
    [TestCase("escaped.exe")]
    public async Task AFileNameWhichLeavesThePackagesIsRefusedAsync(string fileName)
    {
        var package = LocalFeed.LauncherPackage();
        this._feed.Publish(Next, package, fileName: fileName);

        var status = await this.UpdateAsync(Manifest(Next, package)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Rejected));
            Assert.That(this._restarts, Is.Empty);
        });
    }

    /// <summary>Without a launcher block nothing is even asked.</summary>
    [Test]
    public async Task AManifestWithoutALauncherBlockAppliesNothingAsync()
    {
        this._feed.Publish(Next, LocalFeed.LauncherPackage());

        var status = await this.UpdateAsync(Manifest(null, [])).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Rejected));
            Assert.That(this._restarts, Is.Empty);
            Assert.That(this._feed.DownloadedFiles(), Is.Empty);
            Assert.That(this._log.Warnings, Has.Some.Contains(nameof(LauncherUpdateDecision.RejectedNotInManifest)));
        });
    }

    /// <summary>A newer version of the feed which the manifest does not name is refused.</summary>
    [Test]
    public async Task AnotherVersionThanTheManifestIsNotAppliedAsync()
    {
        var package = LocalFeed.LauncherPackage();
        this._feed.Publish("2.0.0", package);

        var status = await this.UpdateAsync(Manifest(Next, package)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Rejected));
            Assert.That(this._restarts, Is.Empty);
            Assert.That(this._log.Warnings, Has.Some.Contains(nameof(LauncherUpdateDecision.RejectedVersionMismatch)));
        });
    }

    /// <summary>A feed without SHA-256 is refused.</summary>
    [Test]
    public async Task AFeedWithoutSha256IsRefusedAsync()
    {
        var package = LocalFeed.LauncherPackage();
        this._feed.Publish(Next, package, withSha256: false);

        var status = await this.UpdateAsync(Manifest(Next, package)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Rejected));
            Assert.That(this._restarts, Is.Empty);
        });
    }

    /// <summary>A version of the manifest which is not newer changes nothing: the feed is not even asked.</summary>
    /// <param name="version">The version of the manifest.</param>
    [TestCase(Installed)]
    [TestCase("0.9.0")]
    public async Task AVersionWhichIsNotNewerDoesNothingAsync(string version)
    {
        var package = LocalFeed.LauncherPackage();
        this._feed.Publish(version, package);
        var engine = new Mock<IUpdateEngine>(MockBehavior.Strict);

        var status = await this.UpdateAsync(Manifest(version, package), engine: engine.Object).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.UpToDate));
            Assert.That(this._restarts, Is.Empty);
            Assert.That(this._feed.DownloadedFiles(), Is.Empty);
        });
    }

    /// <summary>A feed which is ahead of the manifest, or keeps older releases, still gives the named one.</summary>
    [Test]
    public async Task TheReleaseOfTheManifestIsTakenFromAFeedWithNewerOnesAsync()
    {
        var named = LocalFeed.LauncherPackage("named");
        this._feed.Publish(Next, LocalFeed.LauncherPackage("older"));
        this._feed.Publish("1.0.2", named);
        this._feed.Publish("1.0.3", LocalFeed.LauncherPackage("ahead"));

        var status = await this.UpdateAsync(Manifest("1.0.2", named)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Restarting));
            Assert.That(this._restarts, Has.Count.EqualTo(1));
            Assert.That(this._feed.DownloadedFiles(), Is.EqualTo(new[] { $"{LocalFeed.AppId}-1.0.2-full.nupkg" }));
        });
    }

    /// <summary>An optional update downloads first and restarts only once it is allowed to.</summary>
    [Test]
    public async Task AQuietUpdateRestartsOnlyAfterTheClaimAsync()
    {
        var package = LocalFeed.LauncherPackage();
        this._feed.Publish(Next, package);
        var manifest = Manifest(Next, package);
        IReadOnlyList<string> downloadedAtClaim = [];
        var restartsAtClaim = -1;

        var status = await this.UpdateQuietlyAsync(manifest, () =>
        {
            downloadedAtClaim = this._feed.DownloadedFiles();
            restartsAtClaim = this._restarts.Count;
            return manifest;
        }).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Restarting));
            Assert.That(downloadedAtClaim, Has.Count.EqualTo(1));
            Assert.That(restartsAtClaim, Is.Zero);
            Assert.That(this._restarts, Has.Count.EqualTo(1));
        });
    }

    /// <summary>Without permission, or when the publication moved on while waiting, nothing is applied.</summary>
    /// <param name="latest">The version of the latest manifest; <see langword="null"/> refuses the restart.</param>
    [TestCase(null)]
    [TestCase("1.0.2")]
    [TestCase(Installed)]
    public async Task AQuietUpdateWhichIsNoLongerWantedIsPostponedAsync(string? latest)
    {
        var package = LocalFeed.LauncherPackage();
        this._feed.Publish(Next, package);

        var status = await this.UpdateQuietlyAsync(Manifest(Next, package), () => latest is null ? null : Manifest(latest, package))
            .ConfigureAwait(false);

        Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Postponed));
        Assert.That(this._restarts, Is.Empty);
    }

    /// <summary>The speed limit holds the optional download only; the player waits for the required one.</summary>
    [Test]
    public async Task OnlyTheOptionalDownloadIsGivenTheSpeedLimitAsync()
    {
        var package = LocalFeed.LauncherPackage();
        this._feed.Publish(Next, package);
        var manifest = Manifest(Next, package);

        await this.UpdateQuietlyAsync(manifest, () => manifest).ConfigureAwait(false);
        await this.UpdateAsync(manifest).ConfigureAwait(false);

        Assert.That(this._limiters, Is.EqualTo(new[] { this._limiter, null }));
    }

    /// <summary>A package which changed while the update waited is refused.</summary>
    [Test]
    public async Task APackageWhichChangedWhileWaitingIsNotAppliedAsync()
    {
        var package = LocalFeed.LauncherPackage();
        this._feed.Publish(Next, package);
        var manifest = Manifest(Next, package);

        var status = await this.UpdateQuietlyAsync(manifest, () =>
        {
            var downloaded = Path.Combine(this._feed.PackagesFolder, $"{LocalFeed.AppId}-{Next}-full.nupkg");
            File.WriteAllBytes(downloaded, LocalFeed.LauncherPackage("swapped"));
            return manifest;
        }).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Rejected));
            Assert.That(this._restarts, Is.Empty);
            Assert.That(this._log.Warnings, Is.Not.Empty);
        });
    }

    /// <summary>A feed which lacks the release of the manifest changes nothing, and the log says so.</summary>
    [Test]
    public async Task AQuietUpdateWithoutTheReleaseInTheFeedIsLoggedAsync()
    {
        var package = LocalFeed.LauncherPackage();
        this._feed.Publish("1.0.3", package);

        var status = await this.UpdateQuietlyAsync(Manifest(Next, package), () => throw new AssertionException("Nothing to apply."))
            .ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Rejected));
            Assert.That(this._restarts, Is.Empty);
            Assert.That(this._log.Warnings, Has.Some.Contains(nameof(LauncherUpdateDecision.RejectedVersionMismatch)));
        });
    }

    /// <summary>A manifest without a launcher block is normal for an optional update.</summary>
    [Test]
    public async Task AQuietUpdateWithoutALauncherBlockIsSilentAsync()
    {
        var status = await this.UpdateQuietlyAsync(Manifest(null, []), () => null).ConfigureAwait(false);

        Assert.That(status, Is.EqualTo(LauncherUpdateStatus.UpToDate));
        Assert.That(this._log.Warnings, Is.Empty);
    }

    /// <summary>A downloaded update waits through a game and is applied when the game closes.</summary>
    [SuppressMessage("Usage", "VSTHRD003", Justification = "The test ends this task.")]
    [Test]
    public async Task AnUpdateWhichWaitsThroughTheGameIsAppliedWhenItClosesAsync()
    {
        var package = LocalFeed.LauncherPackage();
        this._feed.Publish(Next, package);
        var manifest = Manifest(Next, package);
        var manifests = new Mock<IManifestProvider>();
        manifests.Setup(provider => provider.GetLatestAsync(It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromResult(manifest));
        var remembering = new RememberingManifestProvider(manifests.Object);
        var game = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var engine = new Mock<ILauncherWorkflow>();
        var current = Snapshot(LauncherPhase.Ready);
        engine.Setup(inner => inner.Current).Returns(() => current);
        engine.Setup(inner => inner.StartAsync(It.IsAny<CancellationToken>()))
            .Returns(async () => await remembering.GetLatestAsync(CancellationToken.None).ConfigureAwait(false));
        engine.Setup(inner => inner.ExecutePrimaryActionAsync(It.IsAny<CancellationToken>())).Returns(async () =>
        {
            current = Snapshot(LauncherPhase.Playing);
            await game.Task.ConfigureAwait(false);
            current = Snapshot(LauncherPhase.Ready);
        });

        // The download is held back until the launcher left its rest, so that the update has to wait.
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var updater = this.Updater(manifests.Object, new HeldEngine(this._feed.Engine(Installed, Next), release.Task), [], null);
        using var workflow = new SelfUpdatingWorkflow(engine.Object, updater, Mock.Of<IUpdateNotifier>(), remembering);

        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
        current = Snapshot(LauncherPhase.BlockedByProcess);
        release.SetResult();
        Assert.That(() => this._feed.DownloadedFiles(), Has.Count.EqualTo(1).After(10_000, 20), "The package arrives.");
        await Task.Delay(500).ConfigureAwait(false);
        var play = workflow.ExecutePrimaryActionAsync(CancellationToken.None);
        await Task.Delay(200).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(this._restarts, Is.Empty);
            Assert.That(workflow.OptionalUpdate.IsCompleted, Is.False);
            Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.Playing));
        });

        game.SetResult();
        await play.ConfigureAwait(false);
        await workflow.OptionalUpdate.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(this._restarts, Has.Count.EqualTo(1));
            Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.Applying));
        });
    }

    /// <summary>A copy which was not installed is told so, and nothing is asked.</summary>
    [Test]
    public async Task ACopyWithoutInstallerCannotBeReplacedAsync()
    {
        var engine = new Mock<IUpdateEngine>(MockBehavior.Strict);
        engine.Setup(updates => updates.IsInstalled).Returns(false);

        var status = await this.UpdateAsync(Manifest(Next, []), engine: engine.Object).ConfigureAwait(false);

        Assert.That(status, Is.EqualTo(LauncherUpdateStatus.NotInstalled));
    }

    /// <summary>Without a manifest the update fails and the launcher stays.</summary>
    [Test]
    public async Task WithoutAManifestTheUpdateFailsAsync()
    {
        var manifests = new Mock<IManifestProvider>();
        manifests.Setup(provider => provider.GetLatestAsync(It.IsAny<CancellationToken>()))
            .Throws(new IOException("offline"));

        var status = await this.Updater(manifests.Object, null, [], null).UpdateAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Failed));
        Assert.That(this._restarts, Is.Empty);
    }

    /// <summary>A cancelled update ends as cancelled.</summary>
    [Test]
    public void ACancelledUpdateIsNotAFailure()
    {
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        var manifests = new Mock<IManifestProvider>();
        manifests.Setup(provider => provider.GetLatestAsync(It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromCanceled<VerifiedManifest>(cancelled.Token));
        var updater = this.Updater(manifests.Object, null, [], null);

        Assert.That(async () => await updater.UpdateAsync(cancelled.Token).ConfigureAwait(false), Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>A17: the right hash is not enough once a publisher is pinned.</summary>
    /// <param name="result">What the verification of the program says.</param>
    [TestCase(AuthenticodeResult.NotSigned)]
    [TestCase(AuthenticodeResult.InvalidSignature)]
    [TestCase(AuthenticodeResult.WrongPublisher)]
    public async Task AProgramWithoutThePinnedPublisherIsNotAppliedAsync(AuthenticodeResult result)
    {
        var package = LocalFeed.LauncherPackage();
        this._feed.Publish(Next, package);

        var status = await this.UpdateAsync(Manifest(Next, package), new FixedVerifier(_ => result), [Publisher]).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Rejected));
            Assert.That(this._restarts, Is.Empty);
            Assert.That(this._feed.DownloadedFiles(), Has.None.EndsWith(".nupkg"));
            Assert.That(this._log.Warnings, Has.Some.Contains(result.ToString()));
        });
    }

    /// <summary>A17 with the verification of Windows: unsigned, and signed by somebody else.</summary>
    /// <param name="signedBySomebodyElse">Whether the program of the package carries a real signature.</param>
    [TestCase(false)]
    [TestCase(true)]
    public async Task WindowsRefusesAProgramOfAnotherPublisherAsync(bool signedBySomebodyElse)
    {
        // The .NET host carries an embedded signature of Microsoft.
        var program = signedBySomebodyElse
            ? await File.ReadAllBytesAsync(DotNetHost()).ConfigureAwait(false)
            : "MZ unsigned"u8.ToArray();
        var package = LocalFeed.Package(("lib/app/" + PackagePublisherCheck.MainExecutable, program));
        this._feed.Publish(Next, package);

        var status = await this.UpdateAsync(Manifest(Next, package), new AuthenticodeVerifier(cacheOnly: true), [Publisher]).ConfigureAwait(false);

        Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Rejected));
        Assert.That(this._restarts, Is.Empty);
    }

    /// <summary>With the pinned publisher the update is applied, and the updater of the package is checked too.</summary>
    [Test]
    public async Task ASignedPackageIsAppliedAsync()
    {
        var package = LocalFeed.Package(
            ("lib/app/" + PackagePublisherCheck.MainExecutable, "MZ launcher"u8.ToArray()),
            ("lib/app/" + PackagePublisherCheck.UpdaterExecutable, "MZ updater"u8.ToArray()));
        this._feed.Publish(Next, package);
        var verifier = new FixedVerifier(_ => AuthenticodeResult.Valid);

        var status = await this.UpdateAsync(Manifest(Next, package), verifier, [Publisher]).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Restarting));
            Assert.That(
                verifier.Verified.Distinct(),
                Is.EquivalentTo(new[] { PackagePublisherCheck.MainExecutable, PackagePublisherCheck.UpdaterExecutable }));
        });
    }

    /// <summary>An updater of another publisher inside the package refuses it.</summary>
    [Test]
    public async Task AnUnsignedUpdaterInThePackageIsRefusedAsync()
    {
        var package = LocalFeed.Package(
            ("lib/app/" + PackagePublisherCheck.MainExecutable, "MZ launcher"u8.ToArray()),
            ("lib/app/" + PackagePublisherCheck.UpdaterExecutable, "MZ updater"u8.ToArray()));
        this._feed.Publish(Next, package);
        var verifier = new FixedVerifier(name => name == PackagePublisherCheck.UpdaterExecutable
            ? AuthenticodeResult.NotSigned
            : AuthenticodeResult.Valid);

        var status = await this.UpdateAsync(Manifest(Next, package), verifier, [Publisher]).ConfigureAwait(false);

        Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Rejected));
        Assert.That(this._restarts, Is.Empty);
    }

    /// <summary>A package must hold exactly one program with the expected name.</summary>
    /// <param name="names">The entries of the package.</param>
    [TestCase("lib/app/other.exe")]
    [TestCase("lib/app/MuDynasty.Launcher.App.exe", "lib/app/mudynasty.launcher.app.exe")]
    public async Task APackageWithoutExactlyOneProgramIsRefusedAsync(params string[] names)
    {
        var package = LocalFeed.Package(names.Select(name => (name, "MZ"u8.ToArray())).ToArray());
        this._feed.Publish(Next, package);

        var status = await this.UpdateAsync(Manifest(Next, package), new FixedVerifier(_ => AuthenticodeResult.Valid), [Publisher]).ConfigureAwait(false);

        Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Rejected));
        Assert.That(this._restarts, Is.Empty);
    }

    private static LauncherSnapshot Snapshot(LauncherPhase phase) => new(
        phase, PrimaryAction.None, false, null, null, new ServerStatus(ServerAvailability.Unknown, null), null, Installed, null, 0, [], [], null);

    private static string DotNetHost()
    {
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        return Path.GetFullPath(Path.Combine(runtime, "..", "..", "..", "dotnet.exe"));
    }

    private static VerifiedManifest Manifest(string? version, byte[] package)
    {
        var builder = new ManifestBuilder().AddFile("Main.exe", "MZ game"u8.ToArray(), FileKind.Executable);
        if (version is not null)
        {
            builder.WithLauncher(version, packageSha256: Convert.ToHexStringLower(SHA256.HashData(package)));
        }

        return builder.BuildVerified();
    }

    private Task<LauncherUpdateStatus> UpdateAsync(
        VerifiedManifest manifest,
        IAuthenticodeVerifier? verifier = null,
        IReadOnlyList<PinnedPublisher>? publishers = null,
        string[]? arguments = null,
        IUpdateEngine? engine = null)
    {
        var manifests = new Mock<IManifestProvider>();
        manifests.Setup(provider => provider.GetLatestAsync(It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromResult(manifest));
        return this.Updater(manifests.Object, engine, publishers ?? [], verifier, arguments)
            .UpdateAsync(CancellationToken.None);
    }

    private Task<LauncherUpdateStatus> UpdateQuietlyAsync(VerifiedManifest manifest, Func<VerifiedManifest?> claim)
        => this.Updater(Mock.Of<IManifestProvider>(MockBehavior.Strict), null, [], null)
            .UpdateQuietlyAsync(manifest, _ => Task.FromResult(claim()), CancellationToken.None);

    private VelopackLauncherUpdater Updater(
        IManifestProvider manifests,
        IUpdateEngine? engine,
        IReadOnlyList<PinnedPublisher> publishers,
        IAuthenticodeVerifier? verifier,
        string[]? arguments = null)
    {
        var factory = new Mock<IUpdateEngineFactory>();
        factory.Setup(engines => engines.Create(It.IsAny<Uri>(), It.IsAny<string>(), It.IsAny<IBandwidthLimiter?>()))
            .Returns((Uri _, string version, IBandwidthLimiter? limiter) =>
            {
                this._limiters.Add(limiter);
                return new NoRestartEngine(engine ?? this._feed.Engine(Installed, version), this._restarts);
            });
        var options = new LauncherCoreOptions(
            new LauncherEndpoints([], null, new HashSet<string>(), AllowLoopbackHttp: false),
            new TransferOptions(),
            new LauncherLimits(),
            ManifestChannel.Stable,
            this._feed.Folder,
            0,
            new Version(1, 0, 0, 0),
            [],
            0,
            publishers);
        return new VelopackLauncherUpdater(
            manifests,
            new LauncherUpdateGate(),
            factory.Object,
            new Sha256Hasher(),
            new PackagePublisherCheck(verifier ?? new FixedVerifier(_ => throw new InvalidOperationException("Not pinned."))),
            options,
            this._limiter,
            arguments ?? [],
            this._log);
    }

    // The real updater would end the test process to restart.
    private sealed class NoRestartEngine(IUpdateEngine inner, List<IReadOnlyList<string>> restarts) : IUpdateEngine
    {
        public bool IsInstalled => inner.IsInstalled;

        public Task<UpdateOffer?> CheckAsync(CancellationToken cancellationToken) => inner.CheckAsync(cancellationToken);

        public Task DownloadAsync(Func<string, CancellationToken, Task> verify, CancellationToken cancellationToken)
            => inner.DownloadAsync(verify, cancellationToken);

        public Task RecheckAsync(Func<string, CancellationToken, Task> verify, CancellationToken cancellationToken)
            => inner.RecheckAsync(verify, cancellationToken);

        public void ApplyAndRestart(IReadOnlyList<string> restartArguments) => restarts.Add(restartArguments);
    }

    // A download which only starts when the test lets it.
    private sealed class HeldEngine(IUpdateEngine inner, Task release) : IUpdateEngine
    {
        public bool IsInstalled => inner.IsInstalled;

        public Task<UpdateOffer?> CheckAsync(CancellationToken cancellationToken) => inner.CheckAsync(cancellationToken);

        public async Task DownloadAsync(Func<string, CancellationToken, Task> verify, CancellationToken cancellationToken)
        {
            await release.WaitAsync(cancellationToken).ConfigureAwait(false);
            await inner.DownloadAsync(verify, cancellationToken).ConfigureAwait(false);
        }

        public Task RecheckAsync(Func<string, CancellationToken, Task> verify, CancellationToken cancellationToken)
            => inner.RecheckAsync(verify, cancellationToken);

        public void ApplyAndRestart(IReadOnlyList<string> restartArguments) => inner.ApplyAndRestart(restartArguments);
    }

    private sealed class Sha256Hasher : IFileHasher
    {
        public async ValueTask<Sha256Hash> HashFileAsync(string fullPath, CancellationToken cancellationToken)
            => Sha256Hash.FromBytes(SHA256.HashData(await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false)));

        public ValueTask<Sha256Hash> HashStreamAsync(Stream stream, CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }

    private sealed class FixedVerifier(Func<string, AuthenticodeResult> result) : IAuthenticodeVerifier
    {
        public List<string> Verified { get; } = [];

        public AuthenticodeResult Verify(SafeFileHandle file, string displayPath, IReadOnlyList<PinnedPublisher> publishers)
        {
            var name = Path.GetFileName(displayPath);
            this.Verified.Add(name);
            return result(name);
        }
    }

    private sealed class RecordingLogger : ILogger<VelopackLauncherUpdater>
    {
        public List<string> Warnings { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel >= LogLevel.Warning)
            {
                this.Warnings.Add(formatter(state, exception) + exception);
            }
        }
    }
}
