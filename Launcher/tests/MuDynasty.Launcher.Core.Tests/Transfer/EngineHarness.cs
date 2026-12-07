// <copyright file="EngineHarness.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Transfer;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MuDynasty.Launcher.Core.Apply;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Planning;
using MuDynasty.Launcher.Core.Scanning;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.TestKit;

/// <summary>The parts of the update engine around a temporary installation and a fake CDN.</summary>
internal sealed class EngineHarness : IAsyncDisposable
{
    private readonly List<HttpClient> _clients = [];

    private EngineHarness(FakeCdnServer cdn)
    {
        this.Cdn = cdn;
    }

    /// <summary>Gets the installation.</summary>
    public TempInstall Install { get; } = new();

    /// <summary>Gets the server.</summary>
    public FakeCdnServer Cdn { get; }

    /// <summary>Gets the clock.</summary>
    public FixedTimeProvider Time { get; } = new();

    /// <summary>Gets or sets the transfer options.</summary>
    public TransferOptions Transfer { get; set; } = new(RequestTimeout: TimeSpan.FromSeconds(20));

    /// <summary>Gets the waits between attempts, which do not really wait.</summary>
    public List<TimeSpan> Delays { get; } = [];

    /// <summary>Gets the process detector, which finds nothing unless a test changes it.</summary>
    public Mock<IGameProcessDetector> Processes { get; } = CreateDetector();

    /// <summary>Gets the installation folders.</summary>
    public InstallLayout Layout => this.Install.Layout;

    /// <summary>Gets the index store.</summary>
    public ILocalIndexStore IndexStore => new JsonLocalIndexStore(this.Layout, NullLogger<JsonLocalIndexStore>.Instance);

    /// <summary>Gets the state store.</summary>
    public ILauncherStateStore StateStore => new JsonLauncherStateStore(this.Layout, NullLogger<JsonLauncherStateStore>.Instance);

    /// <summary>Starts a server.</summary>
    /// <returns>The harness.</returns>
    public static async Task<EngineHarness> StartAsync() => new(await FakeCdnServer.StartAsync().ConfigureAwait(false));

    /// <summary>Creates a builder whose packs are on the server, once published.</summary>
    /// <param name="folders">The pack folders on the server, one for each mirror.</param>
    /// <returns>A builder without files.</returns>
    public ManifestBuilder NewManifest(params string[] folders)
    {
        var builder = new ManifestBuilder().ClearFiles();
        builder.BaseUrls.Clear();
        foreach (var folder in folders.Length > 0 ? folders : ["packs/"])
        {
            builder.BaseUrls.Add(this.Cdn.UrlOf(folder).AbsoluteUri);
        }

        return builder;
    }

    /// <summary>Puts the packs of a manifest on every mirror.</summary>
    /// <param name="builder">The manifest.</param>
    /// <returns>The verified manifest.</returns>
    public VerifiedManifest Publish(ManifestBuilder builder)
    {
        var packs = builder.BuildPacks();
        foreach (var baseUrl in builder.BaseUrls)
        {
            this.Cdn.AddPacks(packs, new Uri(baseUrl).AbsolutePath.TrimStart('/'));
        }

        return builder.BuildVerified();
    }

    /// <summary>Gets the options.</summary>
    /// <returns>The options.</returns>
    public LauncherCoreOptions Options() => new(
        new LauncherEndpoints(
            [this.Cdn.UrlOf("manifests/{channel}.json"), this.Cdn.UrlOf("web/{channel}.json")],
            null,
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "cdn.allowed.invalid" },
            AllowLoopbackHttp: true),
        this.Transfer,
        new LauncherLimits(),
        ManifestChannel.Stable,
        this.Layout.Root,
        0,
        new Version(0, 1, 0),
        [this.Cdn.UrlOf("manifests/keys.json"), this.Cdn.UrlOf("web/keys.json")],
        0,
        []);

    /// <summary>Creates a client as the application does.</summary>
    /// <returns>The client.</returns>
    public HttpClient CreateClient()
    {
        var client = new HttpClient(LauncherHttp.CreateHandler(this.Transfer));
        this._clients.Add(client);
        return client;
    }

    /// <summary>Creates a downloader.</summary>
    /// <param name="limiter">The speed limit.</param>
    /// <param name="diskSpace">The free space.</param>
    /// <param name="hasher">Another hasher.</param>
    /// <returns>The downloader.</returns>
    public UpdateDownloader Downloader(IBandwidthLimiter? limiter = null, IDiskSpaceProbe? diskSpace = null, IFileHasher? hasher = null) => new(
        this.CreateClient(),
        this.Options(),
        this.Layout,
        limiter ?? new TokenBucketBandwidthLimiter(TimeProvider.System),
        hasher ?? new FileHasher(),
        diskSpace ?? new DiskSpaceProbe(),
        TimeProvider.System,
        NullLogger<UpdateDownloader>.Instance,
        (delay, _) =>
        {
            lock (this.Delays)
            {
                this.Delays.Add(delay);
            }

            return Task.CompletedTask;
        });

    /// <summary>Creates a manifest provider.</summary>
    /// <param name="options">Other options.</param>
    /// <param name="client">Another client.</param>
    /// <returns>The provider.</returns>
    public ManifestProvider Provider(LauncherCoreOptions? options = null, HttpClient? client = null)
    {
        options ??= this.Options();
        return new ManifestProvider(
            client ?? this.CreateClient(),
            options,
            this.Layout,
            this.StateStore,
            KeysReaderFactory.Create(TestKeys.RootRing, options.Limits),
            ManifestReaderFactory.Create(TestKeys.RootRing, options.Limits),
            this.Time,
            NullLogger<ManifestProvider>.Instance);
    }

    /// <summary>Creates a scanner.</summary>
    /// <returns>The scanner.</returns>
    public FileScanner Scanner() => new(this.Layout, new FileHasher(), NullLogger<FileScanner>.Instance);

    /// <summary>Creates an applier.</summary>
    /// <param name="faults">Where to cut the power.</param>
    /// <param name="batchSize">The files whose journal lines are written together.</param>
    /// <param name="delayAsync">Waits while a file is in use.</param>
    /// <returns>The applier.</returns>
    public JournaledUpdateApplier Applier(
        IApplyFaultInjector? faults = null,
        int batchSize = JournaledUpdateApplier.DefaultJournalBatchSize,
        Func<TimeSpan, CancellationToken, Task>? delayAsync = null) => new(
            this.Layout,
            this.IndexStore,
            this.Processes.Object,
            new FileHasher(),
            NullLogger<JournaledUpdateApplier>.Instance,
            faults,
            delayAsync)
        {
            JournalBatchSize = batchSize,
        };

    /// <summary>Scans the installation and plans the way to a manifest.</summary>
    /// <param name="target">The manifest.</param>
    /// <param name="mode">The scan mode.</param>
    /// <returns>The plan.</returns>
    public async Task<UpdatePlan> PlanAsync(VerifiedManifest target, ScanMode mode = ScanMode.Quick)
    {
        var index = await this.IndexStore.LoadAsync(CancellationToken.None).ConfigureAwait(false);
        var scan = await this.Scanner().ScanAsync(target, index, mode, null, CancellationToken.None).ConfigureAwait(false);
        return new UpdatePlanner().CreatePlan(target, index, scan);
    }

    /// <summary>Downloads and applies a manifest.</summary>
    /// <param name="target">The manifest.</param>
    /// <param name="mode">The scan mode.</param>
    /// <returns>The plan which was applied.</returns>
    public async Task<UpdatePlan> UpdateAsync(VerifiedManifest target, ScanMode mode = ScanMode.Quick)
    {
        var plan = await this.PlanAsync(target, mode).ConfigureAwait(false);
        var staged = await this.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);
        await this.Applier().ApplyAsync(plan, staged, null, CancellationToken.None).ConfigureAwait(false);
        return plan;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        this._clients.ForEach(client => client.Dispose());
        await this.Cdn.DisposeAsync().ConfigureAwait(false);
        this.Install.Dispose();
    }

    private static Mock<IGameProcessDetector> CreateDetector()
    {
        var detector = new Mock<IGameProcessDetector>();
        detector.Setup(mock => mock.FindRunning(It.IsAny<string>())).Returns([]);
        return detector;
    }
}
