// <copyright file="WorkflowHarness.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Workflow;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MuDynasty.Launcher.Core.Apply;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Planning;
using MuDynasty.Launcher.Core.Scanning;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;

/// <summary>
/// The workflow with doubles for every service. A new harness has version A installed and verified, a manifest of
/// that version and a game which ends well; a test changes what it needs.
/// </summary>
internal sealed class WorkflowHarness : IDisposable
{
    private LauncherWorkflow? _workflow;

    /// <summary>Initializes a new instance of the <see cref="WorkflowHarness"/> class.</summary>
    public WorkflowHarness()
    {
        this.Manifest = new ManifestBuilder().BuildVerified();
        this.Index = IndexOf(this.Manifest);
        this.State = new LauncherState(this.Manifest.Manifest.Sequence, TestClock.Now.AddDays(-1), false, 1);

        this.Applier.Setup(mock => mock.RecoverAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                this.Calls.Add("recover");
                return ValueTask.FromResult(JournalRecovery.NothingToDo);
            });
        this.Applier.Setup(mock => mock.ApplyAsync(It.IsAny<UpdatePlan>(), It.IsAny<StagedSet>(), It.IsAny<IProgress<ApplyProgress>?>(), It.IsAny<CancellationToken>()))
            .Returns((UpdatePlan plan, StagedSet _, IProgress<ApplyProgress>? _, CancellationToken _) =>
            {
                this.Calls.Add("apply");
                this.Install(plan);
                return ValueTask.CompletedTask;
            });
        this.StateStore.Setup(mock => mock.LoadAsync(It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromResult(this.State));
        this.StateStore.Setup(mock => mock.SaveAsync(It.IsAny<LauncherState>(), It.IsAny<CancellationToken>()))
            .Returns((LauncherState state, CancellationToken _) =>
            {
                this.State = state;
                return ValueTask.CompletedTask;
            });
        this.IndexStore.Setup(mock => mock.LoadAsync(It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromResult<LocalIndex?>(this.Index));
        this.Provider.Setup(mock => mock.GetLatestAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                this.Calls.Add("manifest");
                return ValueTask.FromResult(this.Manifest);
            });
        this.Scanner.Setup(mock => mock.ScanAsync(
                It.IsAny<VerifiedManifest>(),
                It.IsAny<LocalIndex?>(),
                It.IsAny<ScanMode>(),
                It.IsAny<IProgress<ScanProgress>?>(),
                It.IsAny<CancellationToken>()))
            .Returns((VerifiedManifest manifest, LocalIndex? _, ScanMode mode, IProgress<ScanProgress>? progress, CancellationToken _) =>
            {
                this.Calls.Add("scan " + mode);
                progress?.Report(new ScanProgress(1, manifest.Manifest.Files.Count, 1, 2));
                var findings = manifest.Manifest.Files
                    .Select(file => new FileFinding(file, this.Damaged.GetValueOrDefault(file.Path.Value, FileState.Ok)))
                    .ToList();
                return ValueTask.FromResult(new ScanReport(mode, findings, new Dictionary<ManifestPath, LocalFileRecord>()));
            });
        this.Downloader.Setup(mock => mock.DownloadAsync(It.IsAny<UpdatePlan>(), It.IsAny<IProgress<TransferProgress>?>(), It.IsAny<CancellationToken>()))
            .Returns((UpdatePlan plan, IProgress<TransferProgress>? progress, CancellationToken token) => this.DownloadAsync(plan, progress, token));
        this.Inspector.Setup(mock => mock.InspectAsync(It.IsAny<InstallLayout>(), It.IsAny<VerifiedManifest>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                this.Calls.Add("inspect");
                return ValueTask.FromResult<IReadOnlyList<ExtraFileFinding>>([.. this.Extras]);
            });
        this.Quarantine.Setup(mock => mock.IsolateAsync(It.IsAny<InstallLayout>(), It.IsAny<ExtraFileFinding>(), It.IsAny<CancellationToken>()))
            .Returns((InstallLayout _, ExtraFileFinding finding, CancellationToken _) =>
            {
                this.Calls.Add("isolate " + finding.RelativePath);
                this.Extras.Remove(finding);
                return ValueTask.FromResult(new QuarantineEntry(finding.RelativePath, finding.RelativePath, finding.Reason, TestClock.Now, 1));
            });
        this.Quarantine.Setup(mock => mock.DeleteAsync(It.IsAny<InstallLayout>(), It.IsAny<QuarantineEntry>(), It.IsAny<CancellationToken>()))
            .Returns((InstallLayout _, QuarantineEntry entry, CancellationToken _) =>
            {
                this.Calls.Add("delete " + entry.Id);
                return ValueTask.CompletedTask;
            });
        this.Processes.Setup(mock => mock.FindBlocked(It.IsAny<IReadOnlyList<ProcessRule>>()))
            .Returns(() =>
            {
                this.Calls.Add("processes");
                return [.. this.Blocked];
            });
        this.Config.Setup(mock => mock.ReadAsync(It.IsAny<ClientInfo>(), It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromResult(this.Settings));
        this.Config.Setup(mock => mock.WriteAsync(It.IsAny<ClientInfo>(), It.IsAny<GameSettings>(), It.IsAny<ServerEndpoint>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                this.Calls.Add("config");
                return ValueTask.CompletedTask;
            });
        this.Game.Setup(mock => mock.LaunchAsync(It.IsAny<VerifiedManifest>(), It.IsAny<InstallLayout>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                this.Calls.Add("launch");
                return ValueTask.FromResult(new GameSession(42, this.GameExit.Task, this.Time.GetUtcNow()));
            });
        this.Probe.Setup(mock => mock.GetAsync(It.IsAny<ServerEndpoint>(), It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromResult(new ServerStatus(ServerAvailability.Online, 7)));
        this.GameExit.SetResult(0);
    }

    /// <summary>Gets the installation folders.</summary>
    public TempInstall Folder { get; } = new();

    /// <summary>Gets the clock.</summary>
    public FixedTimeProvider Time { get; } = new();

    /// <summary>Gets what the services were asked to do, in order.</summary>
    public List<string> Calls { get; } = [];

    /// <summary>Gets or sets the manifest of the sources.</summary>
    public VerifiedManifest Manifest { get; set; }

    /// <summary>Gets or sets the local index.</summary>
    public LocalIndex? Index { get; set; }

    /// <summary>Gets or sets the launcher state.</summary>
    public LauncherState State { get; set; }

    /// <summary>Gets the files which a scan does not find as they should be.</summary>
    public Dictionary<string, FileState> Damaged { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the extra files of the game folder.</summary>
    public List<ExtraFileFinding> Extras { get; } = [];

    /// <summary>Gets the blocked programs which run.</summary>
    public List<BlockedProcess> Blocked { get; } = [];

    /// <summary>Gets or sets what the downloader does instead of succeeding.</summary>
    public Func<CancellationToken, Task>? Download { get; set; }

    /// <summary>Gets or sets the settings of the game.</summary>
    public GameSettings Settings { get; set; } = new(1280, 720, true, "Spn", 5, 5);

    /// <summary>Gets or sets the end of the next game; an ended one with the code 0 at first.</summary>
    public TaskCompletionSource<int> GameExit { get; set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Gets or sets the root keys.</summary>
    public TrustedKeyRing Roots { get; set; } = TestKeys.RootRing;

    /// <summary>Gets or sets the channel.</summary>
    public ManifestChannel Channel { get; set; } = ManifestChannel.Stable;

    /// <summary>Gets or sets the guard of "Pause" against double clicks.</summary>
    public TimeSpan PauseGuard { get; set; } = TimeSpan.Zero;

    /// <summary>Gets the applier.</summary>
    public Mock<IUpdateApplier> Applier { get; } = new(MockBehavior.Strict);

    /// <summary>Gets the state store.</summary>
    public Mock<ILauncherStateStore> StateStore { get; } = new(MockBehavior.Strict);

    /// <summary>Gets the index store.</summary>
    public Mock<ILocalIndexStore> IndexStore { get; } = new(MockBehavior.Strict);

    /// <summary>Gets the manifest provider.</summary>
    public Mock<IManifestProvider> Provider { get; } = new(MockBehavior.Strict);

    /// <summary>Gets the scanner.</summary>
    public Mock<IFileScanner> Scanner { get; } = new(MockBehavior.Strict);

    /// <summary>Gets the downloader.</summary>
    public Mock<IUpdateDownloader> Downloader { get; } = new(MockBehavior.Strict);

    /// <summary>Gets the speed limit.</summary>
    public Mock<IBandwidthLimiter> Limiter { get; } = new();

    /// <summary>Gets the inspector of extra files.</summary>
    public Mock<IExtraFileInspector> Inspector { get; } = new(MockBehavior.Strict);

    /// <summary>Gets the quarantine.</summary>
    public Mock<IQuarantine> Quarantine { get; } = new(MockBehavior.Strict);

    /// <summary>Gets the inspector of processes.</summary>
    public Mock<IProcessInspector> Processes { get; } = new(MockBehavior.Strict);

    /// <summary>Gets the configuration of the game.</summary>
    public Mock<IGameConfigStore> Config { get; } = new(MockBehavior.Strict);

    /// <summary>Gets the launcher of the game.</summary>
    public Mock<IGameLauncher> Game { get; } = new(MockBehavior.Strict);

    /// <summary>Gets the server probe.</summary>
    public Mock<IServerStatusProbe> Probe { get; } = new(MockBehavior.Strict);

    /// <summary>Gets the workflow, created on first use.</summary>
    public LauncherWorkflow Workflow => this._workflow ??= new LauncherWorkflow(
        new LauncherCoreOptions(
            new LauncherEndpoints([], null, new HashSet<string>(), false),
            new TransferOptions(),
            new LauncherLimits(),
            this.Channel,
            this.Folder.Layout.Root,
            0,
            new Version(0, 1, 0, 0),
            [],
            0,
            []),
        this.Folder.Layout,
        this.Roots,
        this.Applier.Object,
        this.StateStore.Object,
        this.IndexStore.Object,
        this.Provider.Object,
        this.Scanner.Object,
        new UpdatePlanner(),
        this.Downloader.Object,
        this.Limiter.Object,
        this.Inspector.Object,
        this.Quarantine.Object,
        this.Processes.Object,
        this.Config.Object,
        this.Game.Object,
        this.Probe.Object,
        this.Time,
        NullLogger<LauncherWorkflow>.Instance)
    {
        PauseGuard = this.PauseGuard,
    };

    /// <summary>Gets the latest snapshot.</summary>
    public LauncherSnapshot Now => this.Workflow.Current;

    /// <summary>Makes the index of an installed manifest.</summary>
    /// <param name="manifest">The manifest.</param>
    /// <returns>The index.</returns>
    public static LocalIndex IndexOf(VerifiedManifest manifest) => new(
        manifest.Manifest.Sequence,
        manifest.Manifest.Version,
        manifest.PayloadSha256,
        manifest.Manifest.Files.ToDictionary(file => file.Path, file => new LocalFileRecord(file.Size, DateTime.UnixEpoch, file.Sha256)));

    /// <summary>Starts the workflow.</summary>
    /// <returns>The task.</returns>
    public Task StartAsync() => this.Workflow.StartAsync(CancellationToken.None);

    /// <summary>Presses the main button.</summary>
    /// <returns>The task.</returns>
    public Task PressAsync() => this.Workflow.ExecutePrimaryActionAsync(CancellationToken.None);

    /// <summary>Waits until the workflow is in a phase.</summary>
    /// <param name="phase">The phase.</param>
    /// <returns>The task.</returns>
    public async Task WaitForAsync(LauncherPhase phase)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (this.Now.Phase != phase)
        {
            await Task.Delay(5, limit.Token).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        this._workflow?.Dispose();
        this.Folder.Dispose();
    }

    private void Install(UpdatePlan plan)
    {
        this.Index = IndexOf(plan.Target);
        foreach (var file in plan.ToFetch)
        {
            this.Damaged.Remove(file.Path.Value);
        }
    }

    private async ValueTask<StagedSet> DownloadAsync(UpdatePlan plan, IProgress<TransferProgress>? progress, CancellationToken token)
    {
        this.Calls.Add("download");
        progress?.Report(new TransferProgress(1, 10, 0, plan.ToFetch.Count, 1, null));
        if (this.Download is { } download)
        {
            await download(token).ConfigureAwait(false);
        }

        return new StagedSet(plan.ToFetch.ToDictionary(file => file.Path, file => file.Path.Value));
    }
}
