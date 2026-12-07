// <copyright file="ThrottledDownloadTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Updates;

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MuDynasty.Launcher.App.Updates;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.SelfUpdate;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;
using Velopack.Sources;

/// <summary>The real download of Velopack over HTTP, held to the speed limit and ended in the middle.</summary>
[TestFixture]
[SuppressMessage("Design", "CA1001", Justification = "The tear down disposes the feed and the server.")]
public class ThrottledDownloadTests
{
    private const string Installed = "1.0.0";
    private const string Next = "1.0.1";
    private const int PackageBytes = 400 * 1024;

    private LocalFeed _feed = null!;
    private FakeCdnServer _server = null!;
    private byte[] _package = null!;
    private RecordingLimiter _limiter = null!;

    /// <summary>Publishes a package which cannot be compressed on a server.</summary>
    /// <returns>The task.</returns>
    [SetUp]
    public async Task SetUpAsync()
    {
        this._feed = new LocalFeed();
        this._package = LocalFeed.Package(
            ("lib/app/" + PackagePublisherCheck.MainExecutable, RandomNumberGenerator.GetBytes(PackageBytes)));
        this._feed.Publish(Next, this._package);
        this._server = await FakeCdnServer.StartAsync(this._feed.Folder).ConfigureAwait(false);
        this._limiter = new RecordingLimiter();
    }

    /// <summary>Removes both.</summary>
    /// <returns>The task.</returns>
    [TearDown]
    public async Task TearDownAsync()
    {
        await this._server.DisposeAsync().ConfigureAwait(false);
        this._feed.Dispose();
    }

    /// <summary>Every byte of the package passes the limit, which sets the pace; the feed is not counted.</summary>
    [Test]
    public async Task TheDownloadObeysTheSpeedLimitAsync()
    {
        this._limiter.MaxBytesPerSecond = 200 * 1024;
        var engine = await this.CheckedEngineAsync().ConfigureAwait(false);

        var watch = Stopwatch.StartNew();
        await engine.DownloadAsync((_, _) => Task.CompletedTask, CancellationToken.None).ConfigureAwait(false);
        watch.Stop();

        Assert.Multiple(() =>
        {
            Assert.That(this._limiter.Taken, Is.EqualTo(this._package.Length));

            // Two seconds at the limit, less the last chunk, which is not waited for.
            Assert.That(watch.Elapsed, Is.GreaterThan(TimeSpan.FromSeconds(1.3)));
            Assert.That(this.Downloaded(), Is.EqualTo(this._package));
        });
    }

    /// <summary>A cancellation ends a slow download at once, and the next attempt gets the whole package.</summary>
    [Test]
    public async Task ACancelledDownloadEndsAndCanBeRepeatedAsync()
    {
        this._limiter.MaxBytesPerSecond = 1024;
        var engine = await this.CheckedEngineAsync().ConfigureAwait(false);
        using var cancel = new CancellationTokenSource();
        var download = engine.DownloadAsync((_, _) => Task.CompletedTask, cancel.Token);
        Assert.That(() => this._limiter.Taken, Is.GreaterThan(0).After(10_000, 10));

        await cancel.CancelAsync().ConfigureAwait(false);

        Assert.That(
            async () => await download.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false),
            Throws.InstanceOf<OperationCanceledException>());
        this._limiter.MaxBytesPerSecond = null;
        var again = await this.CheckedEngineAsync().ConfigureAwait(false);
        await again.DownloadAsync((_, _) => Task.CompletedTask, CancellationToken.None).ConfigureAwait(false);
        Assert.That(this.Downloaded(), Is.EqualTo(this._package));
    }

    /// <summary>The repair of the player starts only after the optional download took its last byte.</summary>
    [Test]
    public async Task ARepairStartsOnlyAfterTheOptionalDownloadEndedAsync()
    {
        this._limiter.MaxBytesPerSecond = 1024;
        var manifest = new ManifestBuilder().AddFile("Main.exe", "MZ game"u8.ToArray(), FileKind.Executable)
            .WithLauncher(Next, feed: this._server.BaseUrl.AbsoluteUri, packageSha256: Convert.ToHexStringLower(SHA256.HashData(this._package)))
            .BuildVerified();
        var source = new Mock<IManifestProvider>();
        source.Setup(provider => provider.GetLatestAsync(It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromResult(manifest));
        var manifests = new RememberingManifestProvider(source.Object);
        var engine = new Mock<ILauncherWorkflow>();
        engine.Setup(inner => inner.Current).Returns(new LauncherSnapshot(
            LauncherPhase.Ready, PrimaryAction.Play, true, null, null, new ServerStatus(ServerAvailability.Unknown, null), null, Installed, null, 0, [], [], null));
        engine.Setup(inner => inner.StartAsync(It.IsAny<CancellationToken>()))
            .Returns(async () => await manifests.GetLatestAsync(CancellationToken.None).ConfigureAwait(false));
        using var workflow = new SelfUpdatingWorkflow(engine.Object, this.Updater(source.Object), Mock.Of<IUpdateNotifier>(), manifests);
        var optional = Task.CompletedTask;
        var endedBefore = false;
        var takenDuringTheRepair = -1L;
        engine.Setup(inner => inner.RepairAsync(It.IsAny<CancellationToken>())).Returns(async () =>
        {
            endedBefore = optional.IsCompleted;
            var before = this._limiter.Taken;
            await Task.Delay(300).ConfigureAwait(false);
            takenDuringTheRepair = this._limiter.Taken - before;
        });
        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
        Assert.That(() => this._limiter.Taken, Is.GreaterThan(0).After(10_000, 10));
        optional = workflow.OptionalUpdate;

        await workflow.RepairAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(endedBefore, Is.True);
            Assert.That(takenDuringTheRepair, Is.Zero);
            Assert.That(workflow.OptionalUpdate, Is.Not.SameAs(optional), "It starts again at the next rest.");
        });
        workflow.Dispose();
        await workflow.OptionalUpdate.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
    }

    /// <summary>Both kinds of feed download through the bounded downloader, with the limit and without one.</summary>
    [Test]
    public void BothKindsOfFeedAreHeldToTheLimit()
    {
        var factory = new VelopackUpdateEngineFactory(null);

        var github = (GithubSource)factory.SourceOf(new Uri("https://github.com/mu-dynasty/launcher/"), this._limiter);
        var web = (SimpleWebSource)factory.SourceOf(this._server.BaseUrl, this._limiter);

        Assert.Multiple(() =>
        {
            Assert.That(github.Downloader, Is.InstanceOf<ThrottledFileDownloader>());
            Assert.That(web.Downloader, Is.InstanceOf<ThrottledFileDownloader>());
            Assert.That(
                ((SimpleWebSource)factory.SourceOf(this._server.BaseUrl)).Downloader,
                Is.InstanceOf<ThrottledFileDownloader>());
        });
    }

    /// <summary>
    /// A server which announces a small package and sends far more is refused at the largest size: no more than that
    /// is written, the address is asked once, and nothing stays behind. This holds for the optional and for the
    /// required update.
    /// </summary>
    /// <param name="limited">Whether the speed limit applies, as it does for the optional update.</param>
    /// <returns>The task.</returns>
    [TestCase(true)]
    [TestCase(false)]
    public async Task APackageWhichGrowsPastTheLargestSizeIsRefusedAsync(bool limited)
    {
        const int Largest = 1024 * 1024;
        this._server.Handle($"{LocalFeed.AppId}-{Next}-full.nupkg", async context =>
        {
            var chunk = new byte[64 * 1024];
            for (var sent = 0; sent < 40 * Largest; sent += chunk.Length)
            {
                await context.Response.Body.WriteAsync(chunk, context.RequestAborted).ConfigureAwait(false);
            }
        });
        var engine = await this.CheckedEngineAsync(limited ? this._limiter : null, new LauncherLimits(MaxFileBytes: Largest))
            .ConfigureAwait(false);

        Assert.That(
            async () => await engine.DownloadAsync((_, _) => Task.CompletedTask, CancellationToken.None)
                .WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false),
            Throws.InstanceOf<LauncherPackageRejectedException>().With.Message.Contains("larger than"));
        Assert.Multiple(() =>
        {
            Assert.That(Directory.GetFiles(this._feed.PackagesFolder, "*.nupkg*"), Is.Empty);
            Assert.That(this._limiter.Taken, limited ? Is.InRange(1, Largest) : Is.Zero);
            Assert.That(
                this._server.Requests.Count(request => request.Path.EndsWith(".nupkg", StringComparison.OrdinalIgnoreCase)),
                Is.EqualTo(1));
        });
    }

    /// <summary>The downloader itself deletes what it wrote of a refused package.</summary>
    [Test]
    public void ARefusedDownloadLeavesNoFile()
    {
        var target = Path.Combine(this._feed.PackagesFolder, "large.bin");

        Assert.That(
            async () => await new ThrottledFileDownloader(null, this._package.Length - 1)
                .DownloadFile(this._server.UrlOf($"{LocalFeed.AppId}-{Next}-full.nupkg").AbsoluteUri, target, _ => { })
                .ConfigureAwait(false),
            Throws.InstanceOf<LauncherPackageRejectedException>());
        Assert.That(File.Exists(target), Is.False);
    }

    /// <summary>The bound counts what is written: the largest size passes, one byte more writes nothing.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task OnlyTheLargestSizeIsWrittenAsync()
    {
        using var target = new MemoryStream();
        var bounded = new ThrottledWriteStream(target, null, 10, CancellationToken.None);
        await using (bounded.ConfigureAwait(false))
        {
            await bounded.WriteAsync(new byte[10]).ConfigureAwait(false);

            Assert.That(
                async () => await bounded.WriteAsync(new byte[1]).ConfigureAwait(false),
                Throws.InstanceOf<LauncherPackageRejectedException>());
        }

        Assert.That(target.Length, Is.EqualTo(10));
    }

    /// <summary>
    /// The time limit of Velopack (30 minutes) only covers the wait for the answer: a download which the speed limit
    /// makes longer than it still ends well. A version of Velopack which cut the body would fail here.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ADownloadWhichOutlastsTheTimeLimitEndsWellAsync()
    {
        var timeLimit = TimeSpan.FromSeconds(0.6);
        this._limiter.MaxBytesPerSecond = 200 * 1024;
        var target = Path.Combine(this._feed.PackagesFolder, "slow.bin");
        var watch = Stopwatch.StartNew();

        await new ThrottledFileDownloader(this._limiter, this._package.Length)
            .DownloadFile(
                this._server.UrlOf($"{LocalFeed.AppId}-{Next}-full.nupkg").AbsoluteUri,
                target,
                _ => { },
                timeout: timeLimit.TotalMinutes)
            .ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(watch.Elapsed, Is.GreaterThan(2 * timeLimit));
            Assert.That(File.ReadAllBytes(target), Is.EqualTo(this._package));
        });
    }

    /// <summary>A server which never answers is still given up after the time limit.</summary>
    [Test]
    public void AServerWhichNeverAnswersIsGivenUp()
    {
        this._server.Inject(Fault.Hang());

        Assert.That(
            async () => await new ThrottledFileDownloader(null, this._package.Length)
                .DownloadFile(
                    this._server.UrlOf("silent.bin").AbsoluteUri,
                    Path.Combine(this._feed.PackagesFolder, "silent.bin"),
                    _ => { },
                    timeout: TimeSpan.FromSeconds(0.5).TotalMinutes)
                .WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false),
            Throws.InstanceOf<OperationCanceledException>());
    }

    private Task<IUpdateEngine> CheckedEngineAsync() => this.CheckedEngineAsync(this._limiter, null);

    private async Task<IUpdateEngine> CheckedEngineAsync(IBandwidthLimiter? limiter, LauncherLimits? limits)
    {
        var engine = new VelopackUpdateEngineFactory(null, this._feed.Installation(Installed), limits)
            .Create(this._server.BaseUrl, Next, limiter);
        Assert.That(await engine.CheckAsync(CancellationToken.None).ConfigureAwait(false), Is.Not.Null);
        return engine;
    }

    private byte[] Downloaded()
        => File.ReadAllBytes(Path.Combine(this._feed.PackagesFolder, $"{LocalFeed.AppId}-{Next}-full.nupkg"));

    // Nothing is applied here, so the real updater never restarts.
    private VelopackLauncherUpdater Updater(IManifestProvider manifests)
        => new(
            manifests,
            new LauncherUpdateGate(),
            new VelopackUpdateEngineFactory(null, this._feed.Installation(Installed)),
            Mock.Of<IFileHasher>(MockBehavior.Strict),
            new PackagePublisherCheck(Mock.Of<IAuthenticodeVerifier>(MockBehavior.Strict)),
            new LauncherCoreOptions(
                new LauncherEndpoints([], null, new HashSet<string>(), AllowLoopbackHttp: false),
                new TransferOptions(),
                new LauncherLimits(),
                ManifestChannel.Stable,
                this._feed.Folder,
                0,
                new Version(1, 0, 0, 0),
                [],
                0,
                []),
            this._limiter,
            [],
            NullLogger<VelopackLauncherUpdater>.Instance);

    // The real limiter, which also counts what passed it.
    private sealed class RecordingLimiter : IBandwidthLimiter
    {
        private readonly TokenBucketBandwidthLimiter _inner = new(TimeProvider.System);
        private long _taken;

        public long Taken => Interlocked.Read(ref this._taken);

        public long? MaxBytesPerSecond
        {
            get => this._inner.MaxBytesPerSecond;
            set => this._inner.MaxBytesPerSecond = value;
        }

        public async ValueTask WaitAsync(int bytes, CancellationToken cancellationToken)
        {
            await this._inner.WaitAsync(bytes, cancellationToken).ConfigureAwait(false);
            Interlocked.Add(ref this._taken, bytes);
        }
    }
}
