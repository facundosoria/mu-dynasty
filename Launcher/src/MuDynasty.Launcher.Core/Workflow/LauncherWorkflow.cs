// <copyright file="LauncherWorkflow.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Workflow;

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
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

/// <summary>The state machine of the launcher (plan §4.2, architecture §3.8).</summary>
/// <remarks>
/// One operation runs at a time. A request which arrives while another one runs is ignored, so that a double click
/// never installs or starts the game twice; only "Pause" acts on the running one. A request which arrives after
/// the running operation already showed a usable button waits for it to end.
/// </remarks>
internal sealed partial class LauncherWorkflow : ILauncherWorkflow, IDisposable
{
    /// <summary>A game which ends with an error before this time is checked completely the next time.</summary>
    public static readonly TimeSpan EarlyExit = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan DefaultPauseGuard = TimeSpan.FromMilliseconds(500);

    private readonly LauncherCoreOptions _options;
    private readonly InstallLayout _layout;
    private readonly TrustedKeyRing _roots;
    private readonly IUpdateApplier _applier;
    private readonly ILauncherStateStore _stateStore;
    private readonly ILocalIndexStore _indexStore;
    private readonly IManifestProvider _manifestProvider;
    private readonly IFileScanner _scanner;
    private readonly IUpdatePlanner _planner;
    private readonly IUpdateDownloader _downloader;
    private readonly IBandwidthLimiter _limiter;
    private readonly IExtraFileInspector _extraFileInspector;
    private readonly IQuarantine _quarantine;
    private readonly IProcessInspector _processInspector;
    private readonly IGameConfigStore _configStore;
    private readonly IGameLauncher _gameLauncher;
    private readonly IServerStatusProbe _serverProbe;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<LauncherWorkflow> _logger;

    private readonly SnapshotPublisher _publisher;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Lock _pausing = new();

    private int _generation;
    private bool _disposed;
    private WorkflowStage _stage;
    private CancellationTokenSource? _download;
    private long _downloadStartedAt;

    // What the snapshots show. Only the running operation changes it.
    private VerifiedManifest? _manifest;
    private string? _installedVersion;
    private Assessment? _paused;
    private TransferProgress? _transfer;
    private ApplyProgress? _apply;
    private int _repaired;
    private IReadOnlyList<ExtraFileFinding> _extraFiles = [];
    private IReadOnlyList<BlockedProcess> _blockedProcesses = [];
    private ServerStatus _server = new(ServerAvailability.Unknown, null);
    private int _probe;

    /// <summary>Initializes a new instance of the <see cref="LauncherWorkflow"/> class.</summary>
    /// <param name="options">The options.</param>
    /// <param name="layout">The installation folders.</param>
    /// <param name="roots">The root keys of the launcher.</param>
    /// <param name="applier">The applier.</param>
    /// <param name="stateStore">The launcher state.</param>
    /// <param name="indexStore">The local index.</param>
    /// <param name="manifestProvider">The source of manifests.</param>
    /// <param name="scanner">The scanner.</param>
    /// <param name="planner">The planner.</param>
    /// <param name="downloader">The downloader.</param>
    /// <param name="limiter">The speed limit.</param>
    /// <param name="extraFileInspector">Finds extra files.</param>
    /// <param name="quarantine">The quarantine.</param>
    /// <param name="processInspector">Finds blocked programs.</param>
    /// <param name="configStore">The configuration of the game.</param>
    /// <param name="gameLauncher">Starts the game.</param>
    /// <param name="serverProbe">Asks for the state of the server.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="logger">The logger.</param>
    public LauncherWorkflow(
        LauncherCoreOptions options,
        InstallLayout layout,
        TrustedKeyRing roots,
        IUpdateApplier applier,
        ILauncherStateStore stateStore,
        ILocalIndexStore indexStore,
        IManifestProvider manifestProvider,
        IFileScanner scanner,
        IUpdatePlanner planner,
        IUpdateDownloader downloader,
        IBandwidthLimiter limiter,
        IExtraFileInspector extraFileInspector,
        IQuarantine quarantine,
        IProcessInspector processInspector,
        IGameConfigStore configStore,
        IGameLauncher gameLauncher,
        IServerStatusProbe serverProbe,
        TimeProvider timeProvider,
        ILogger<LauncherWorkflow> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        this._options = options;
        this._layout = layout;
        this._roots = roots;
        this._applier = applier;
        this._stateStore = stateStore;
        this._indexStore = indexStore;
        this._manifestProvider = manifestProvider;
        this._scanner = scanner;
        this._planner = planner;
        this._downloader = downloader;
        this._limiter = limiter;
        this._extraFileInspector = extraFileInspector;
        this._quarantine = quarantine;
        this._processInspector = processInspector;
        this._configStore = configStore;
        this._gameLauncher = gameLauncher;
        this._serverProbe = serverProbe;
        this._timeProvider = timeProvider;
        this._logger = logger;

        var initial = new LauncherSnapshot(
            LauncherPhase.Starting,
            PrimaryAction.None,
            false,
            null,
            null,
            this._server,
            null,
            Normalize(options.LauncherVersion).ToString(3),
            null,
            0,
            [],
            [],
            null);
        this._publisher = new SnapshotPublisher(initial, timeProvider, snapshot => this.SnapshotChanged?.Invoke(this, snapshot), logger);
    }

    /// <inheritdoc />
    public event EventHandler<LauncherSnapshot>? SnapshotChanged;

    /// <inheritdoc />
    public LauncherSnapshot Current => this._publisher.Current;

    /// <summary>Gets the time at the start of a download in which "Pause" is ignored, against double clicks.</summary>
    internal TimeSpan PauseGuard { get; init; } = DefaultPauseGuard;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
        => this.RunExclusiveAsync(this.StartCoreAsync, cancellationToken);

    /// <inheritdoc />
    public Task ExecutePrimaryActionAsync(CancellationToken cancellationToken)
    {
        var current = this.Current;
        if (current.Action == PrimaryAction.Pause)
        {
            this.Pause();
            return Task.CompletedTask;
        }

        Func<CancellationToken, Task>? operation = current.Action switch
        {
            PrimaryAction.Install or PrimaryAction.Update => this.InstallOrUpdateAsync,
            PrimaryAction.Resume => this.ResumeAsync,
            PrimaryAction.Play => this.PlayAsync,
            PrimaryAction.Review => this.ReviewAsync,

            // Replacing the launcher itself is the job of the self update; until then the version is asked again.
            PrimaryAction.Retry or PrimaryAction.UpdateLauncher => this.StartCoreAsync,
            _ => null,
        };
        return operation is null || !current.ActionEnabled
            ? Task.CompletedTask
            : this.RunExclusiveAsync(operation, cancellationToken);
    }

    /// <inheritdoc />
    public Task RepairAsync(CancellationToken cancellationToken)
        => this.RunExclusiveAsync(this.RepairCoreAsync, cancellationToken);

    /// <inheritdoc />
    public Task IsolateExtraFilesAsync(CancellationToken cancellationToken)
        => this.RunExclusiveAsync(this.IsolateCoreAsync, cancellationToken);

    /// <inheritdoc />
    public Task DeleteExtraFilesAsync(IReadOnlyList<ExtraFileFinding> findings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(findings);

        // The order of the inspection stays: a stream has to be removed before the file which carries it.
        var accepted = this.Current.ExtraFiles.Where(findings.Contains).ToList();
        return accepted.Count == 0
            ? Task.CompletedTask
            : this.RunExclusiveAsync(token => this.DeleteCoreAsync(accepted, token), cancellationToken);
    }

    /// <inheritdoc />
    public void SetBandwidthLimit(long? bytesPerSecond)
        => this._limiter.MaxBytesPerSecond = bytesPerSecond is > 0 ? bytesPerSecond : null;

    /// <inheritdoc />
    public void Dispose()
    {
        if (this._disposed)
        {
            return;
        }

        // The gate is not disposed: an operation which is ending still releases it.
        this._disposed = true;
        this._lifetime.Cancel();
        this._publisher.Dispose();
    }

    private static Version Normalize(Version version)
        => new(version.Major, version.Minor, Math.Max(0, version.Build));

    // A version which cannot be compared counts as newer: the launcher then asks for an update instead of playing.
    private static bool IsNewerThan(string required, Version launcher)
    {
        var end = required.AsSpan().IndexOfAny('-', '+');
        return !Version.TryParse(end < 0 ? required : required[..end], out var version)
            || Normalize(version) > Normalize(launcher);
    }

    private static PrimaryAction ActionOf(LauncherPhase phase) => phase switch
    {
        LauncherPhase.NotInstalled => PrimaryAction.Install,
        LauncherPhase.Downloading => PrimaryAction.Pause,
        LauncherPhase.Paused => PrimaryAction.Resume,
        LauncherPhase.UpdateAvailable => PrimaryAction.Update,
        LauncherPhase.Ready => PrimaryAction.Play,
        LauncherPhase.BlockedByExtraFiles or LauncherPhase.BlockedByProcess => PrimaryAction.Review,
        LauncherPhase.LauncherOutdated => PrimaryAction.UpdateLauncher,
        LauncherPhase.Error => PrimaryAction.Retry,
        _ => PrimaryAction.None,
    };

    private static bool IsBlocking(ExtraFileFinding finding) => finding.Action == ExtraFileAction.Block;

    // The findings which the player sees.
    private static List<ExtraFileFinding> Shown(IEnumerable<ExtraFileFinding> findings)
        => findings.Where(finding => finding.Action is ExtraFileAction.Block or ExtraFileAction.Warn).ToList();

    private async Task RunExclusiveAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
    {
        var seen = Volatile.Read(ref this._generation);
        if (!await this._gate.WaitAsync(0, cancellationToken).ConfigureAwait(false))
        {
            // "Pause" is a usable button too, but the download behind it still runs.
            var current = this.Current;
            if (!current.ActionEnabled || current.Phase == LauncherPhase.Downloading)
            {
                return;
            }

            await this._gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        }

        try
        {
            // Another operation ran since this one was asked for: the player answered a state which is gone.
            if (seen != this._generation || this._disposed)
            {
                return;
            }

            Volatile.Write(ref this._generation, seen + 1);

            // Before the caller goes on: a click which follows at once finds no usable button.
            this._publisher.Update(snapshot => snapshot with { ActionEnabled = false });
            await Task.Run(() => this.GuardAsync(operation, cancellationToken), CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            this._gate.Release();
        }
    }

    [SuppressMessage("Design", "CA1031", Justification = "Every failure becomes the error phase; the window never gets an exception.")]
    private async Task GuardAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
    {
        try
        {
            await operation(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            this.Show(LauncherPhase.Error, new LauncherMessage(LauncherErrorCode.Unexpected, null, "The operation was cancelled."));
            throw;
        }
        catch (Exception exception)
        {
            this.LogFailed(this._stage, exception);
            this.Show(LauncherPhase.Error, FailureMessages.For(this._stage, exception));
        }
    }

    private async Task StartCoreAsync(CancellationToken cancellationToken)
    {
        if (await this.CheckVersionAsync(cancellationToken).ConfigureAwait(false))
        {
            await this.SettleAsync(forceFull: false, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task InstallOrUpdateAsync(CancellationToken cancellationToken)
    {
        if (this._manifest is null && !await this.CheckVersionAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        this._repaired = 0;
        var assessment = await this.AssessAsync(forceFull: false, cancellationToken).ConfigureAwait(false);
        await this.InstallAndShowAsync(assessment, cancellationToken).ConfigureAwait(false);
    }

    private async Task ResumeAsync(CancellationToken cancellationToken)
    {
        if (this._paused is not { } assessment)
        {
            await this.InstallOrUpdateAsync(cancellationToken).ConfigureAwait(false);
            return;
        }

        this._paused = null;
        await this.InstallAndShowAsync(assessment, cancellationToken).ConfigureAwait(false);
    }

    private async Task RepairCoreAsync(CancellationToken cancellationToken)
    {
        if (!await this.CheckVersionAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        this.Show(LauncherPhase.VerifyingFiles);
        if (!await this.PassesChecksAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        var assessment = await this.AssessAsync(forceFull: true, cancellationToken).ConfigureAwait(false);
        await this.InstallAndShowAsync(assessment, cancellationToken).ConfigureAwait(false);
    }

    private async Task ReviewAsync(CancellationToken cancellationToken)
    {
        if (this._manifest is null && !await this.CheckVersionAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        this.Show(LauncherPhase.VerifyingFiles);
        await this.RecheckAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task IsolateCoreAsync(CancellationToken cancellationToken)
    {
        if (this._manifest is null && !await this.CheckVersionAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        this.Show(LauncherPhase.VerifyingFiles);
        this._stage = WorkflowStage.Integrity;
        var findings = await this._extraFileInspector.InspectAsync(this._layout, this._manifest!, cancellationToken).ConfigureAwait(false);
        foreach (var finding in findings.Where(finding => finding.Action is ExtraFileAction.Block or ExtraFileAction.Quarantine))
        {
            await this.RemoveAsync(finding, delete: false, cancellationToken).ConfigureAwait(false);
        }

        await this.RecheckAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task DeleteCoreAsync(IReadOnlyList<ExtraFileFinding> findings, CancellationToken cancellationToken)
    {
        if (this._manifest is null && !await this.CheckVersionAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        this.Show(LauncherPhase.VerifyingFiles);
        this._stage = WorkflowStage.Integrity;
        foreach (var finding in findings)
        {
            await this.RemoveAsync(finding, delete: true, cancellationToken).ConfigureAwait(false);
        }

        await this.RecheckAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task PlayAsync(CancellationToken cancellationToken)
    {
        if (this._manifest is null && !await this.CheckVersionAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        this._repaired = 0;
        this.Show(LauncherPhase.VerifyingFiles);
        if (!await this.PassesChecksAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        var assessment = await this.AssessAsync(forceFull: false, cancellationToken).ConfigureAwait(false);
        if (!await this.InstallAsync(assessment, cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        var manifest = this._manifest!;
        this._stage = WorkflowStage.Launch;
        var client = manifest.Manifest.Client;
        var settings = await this._configStore.ReadAsync(client, cancellationToken).ConfigureAwait(false);
        await this._configStore.WriteAsync(client, settings, manifest.Manifest.Server, cancellationToken).ConfigureAwait(false);

        GameSession session;
        try
        {
            session = await this._gameLauncher.LaunchAsync(manifest, this._layout, cancellationToken).ConfigureAwait(false);
        }
        catch (ExecutableMismatchException)
        {
            await this.RequestFullCheckAsync().ConfigureAwait(false);
            throw;
        }
        catch (ExtraFilesBlockedException blocked)
        {
            this._extraFiles = Shown(blocked.Findings);
            this.Show(LauncherPhase.BlockedByExtraFiles);
            return;
        }

        this.Show(LauncherPhase.Playing);
        this.ProbeServer();
        var exitCode = await session.Exited.WaitAsync(cancellationToken).ConfigureAwait(false);
        this.LogGameEnded(exitCode);
        if (exitCode != 0 && this._timeProvider.GetUtcNow() - session.StartedAt < EarlyExit)
        {
            await this.RequestFullCheckAsync().ConfigureAwait(false);
        }

        this.ProbeServer();
        this.Show(LauncherPhase.Ready);
    }

    // Recovery, manifest and launcher version. Returns whether the workflow can go on.
    private async Task<bool> CheckVersionAsync(CancellationToken cancellationToken)
    {
        this._manifest = null;
        this._paused = null;
        this._transfer = null;
        this._repaired = 0;
        this._extraFiles = [];
        this._blockedProcesses = [];
        this.Show(LauncherPhase.Starting);

        this._stage = WorkflowStage.Recover;
        if (await this._applier.RecoverAsync(cancellationToken).ConfigureAwait(false) != JournalRecovery.NothingToDo)
        {
            await this.RequestFullCheckAsync().ConfigureAwait(false);
        }

        if (this._options.Channel == ManifestChannel.Stable && this._roots.Keys.Count == 0)
        {
            this.Show(LauncherPhase.Error, new LauncherMessage(LauncherErrorCode.NoTrustedKeys, null, "No root key is built in."));
            return false;
        }

        this._stage = WorkflowStage.Fetch;
        this._installedVersion = (await this._indexStore.LoadAsync(cancellationToken).ConfigureAwait(false))?.Version;
        this.Show(LauncherPhase.CheckingVersion);
        this._manifest = await this._manifestProvider.GetLatestAsync(cancellationToken).ConfigureAwait(false);
        this.ProbeServer();

        var required = this._manifest.Manifest.MinLauncherVersion;
        if (IsNewerThan(required, this._options.LauncherVersion))
        {
            this.Show(LauncherPhase.LauncherOutdated, new LauncherMessage(LauncherErrorCode.None, required, null));
            return false;
        }

        return true;
    }

    // Shows what the installation needs, without changing the files of the game.
    private async Task SettleAsync(bool forceFull, CancellationToken cancellationToken)
    {
        this._stage = WorkflowStage.Scan;
        var index = await this._indexStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (index is null && !this.HasGameFiles())
        {
            this.Show(LauncherPhase.NotInstalled);
            return;
        }

        var assessment = await this.AssessAsync(forceFull, cancellationToken).ConfigureAwait(false);
        if (!assessment.Plan.IsEmpty)
        {
            this.Show(LauncherPhase.UpdateAvailable);
        }
        else if (await this.InstallAsync(assessment, cancellationToken).ConfigureAwait(false))
        {
            this.Show(LauncherPhase.Ready);
        }
    }

    private async Task RecheckAsync(CancellationToken cancellationToken)
    {
        if (await this.PassesChecksAsync(cancellationToken).ConfigureAwait(false))
        {
            await this.SettleAsync(forceFull: false, cancellationToken).ConfigureAwait(false);
        }
    }

    // Extra files first, then programs. Shows the blocking phase itself.
    private async Task<bool> PassesChecksAsync(CancellationToken cancellationToken)
    {
        var manifest = this._manifest!;
        this._stage = WorkflowStage.Integrity;
        var findings = await this._extraFileInspector.InspectAsync(this._layout, manifest, cancellationToken).ConfigureAwait(false);
        foreach (var finding in findings.Where(finding => finding.Action == ExtraFileAction.Quarantine))
        {
            await this.RemoveAsync(finding, delete: false, cancellationToken).ConfigureAwait(false);
        }

        this._extraFiles = Shown(findings);
        this._blockedProcesses = [];
        if (this._extraFiles.Any(IsBlocking))
        {
            this.Show(LauncherPhase.BlockedByExtraFiles);
            return false;
        }

        this._blockedProcesses = this._processInspector.FindBlocked(manifest.Manifest.Integrity.ProcessBlocklist);
        if (this._blockedProcesses.Count > 0)
        {
            this.Show(LauncherPhase.BlockedByProcess);
            return false;
        }

        return true;
    }

    private async Task RemoveAsync(ExtraFileFinding finding, bool delete, CancellationToken cancellationToken)
    {
        // The player repairs these folders; the quarantine refuses them.
        if (finding.Reason == ExtraFileReason.CaseSensitiveDirectory)
        {
            return;
        }

        try
        {
            var entry = await this._quarantine.IsolateAsync(this._layout, finding, cancellationToken).ConfigureAwait(false);
            if (delete)
            {
                await this._quarantine.DeleteAsync(this._layout, entry, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            // It is already gone, for example together with its folder; the next inspection tells.
            this.LogAlreadyGone(finding.RelativePath);
        }
    }

    private async Task<Assessment> AssessAsync(bool forceFull, CancellationToken cancellationToken)
    {
        var manifest = this._manifest!;
        this._stage = WorkflowStage.Scan;
        var index = await this._indexStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        this._installedVersion = index?.Version;
        var state = await this._stateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        var interval = TimeSpan.FromDays(manifest.Manifest.Integrity.FullCheckIntervalDays);
        var full = forceFull
            || state.FullCheckRequested
            || state.LastFullCheck is not { } last
            || this._timeProvider.GetUtcNow() - last >= interval
            || index?.Version != manifest.Manifest.Version;
        return await this.ScanAsync(index, full ? ScanMode.Full : ScanMode.Quick, cancellationToken).ConfigureAwait(false);
    }

    private async Task<Assessment> ScanAsync(LocalIndex? index, ScanMode mode, CancellationToken cancellationToken)
    {
        var manifest = this._manifest!;
        this._stage = WorkflowStage.Scan;
        this.Show(LauncherPhase.VerifyingFiles);
        var progress = new DirectProgress<ScanProgress>(scan => this.Show(LauncherPhase.VerifyingFiles, scan: scan));
        var report = await this._scanner.ScanAsync(manifest, index, mode, progress, cancellationToken).ConfigureAwait(false);
        return new Assessment(this._planner.CreatePlan(manifest, index, report), index, mode);
    }

    private async Task InstallAndShowAsync(Assessment assessment, CancellationToken cancellationToken)
    {
        if (await this.InstallAsync(assessment, cancellationToken).ConfigureAwait(false))
        {
            this.Show(LauncherPhase.Ready);
        }
    }

    // Brings the installation to the manifest. Returns whether it is there; if not, the phase was shown.
    private async Task<bool> InstallAsync(Assessment assessment, CancellationToken cancellationToken)
    {
        var manifest = this._manifest!;
        var retried = false;
        while (true)
        {
            var plan = assessment.Plan;
            if (plan.IsEmpty && assessment.Index?.ManifestPayloadSha256 == manifest.PayloadSha256)
            {
                break;
            }

            // Without anything to change, applying only records which version is installed.
            var staged = plan.IsEmpty
                ? new StagedSet(new Dictionary<ManifestPath, string>())
                : await this.DownloadAsync(assessment, cancellationToken).ConfigureAwait(false);
            if (staged is null)
            {
                return false;
            }

            this._stage = WorkflowStage.Apply;
            this._apply = null;
            if (!plan.IsEmpty)
            {
                this.Show(LauncherPhase.Applying);
            }

            var progress = new DirectProgress<ApplyProgress>(apply =>
            {
                this._apply = apply;
                this.Show(LauncherPhase.Applying);
            });
            try
            {
                await this._applier.ApplyAsync(plan, staged, progress, cancellationToken).ConfigureAwait(false);
                break;
            }
            catch (Exception exception) when (exception is not (OperationCanceledException or GameRunningException))
            {
                this.LogApplyFailed(exception);
                var fresh = await this.RecoverAfterFailedApplyAsync(cancellationToken).ConfigureAwait(false);

                // A refused plan is a mistake of this flow, not something to tell the player: plan again, once.
                if (exception is InvalidOperationException && !retried && fresh is not null)
                {
                    retried = true;
                    assessment = fresh;
                    continue;
                }

                this._stage = WorkflowStage.Apply;
                throw;
            }
        }

        if (assessment.Mode == ScanMode.Full)
        {
            await this.MarkFullCheckAsync().ConfigureAwait(false);
        }

        this._installedVersion = manifest.Manifest.Version;
        if (assessment.Plan.IsEmpty)
        {
            return true;
        }

        var repaired = assessment.Index?.Sequence == manifest.Manifest.Sequence ? assessment.Plan.RepairedCount : 0;
        var index = await this._indexStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        var verified = await this.ScanAsync(index, ScanMode.Quick, cancellationToken).ConfigureAwait(false);
        if (!verified.Plan.IsEmpty)
        {
            this.Show(LauncherPhase.UpdateAvailable);
            return false;
        }

        this._repaired = repaired;
        return true;
    }

    // Returns null when the download was paused.
    private async Task<StagedSet?> DownloadAsync(Assessment assessment, CancellationToken cancellationToken)
    {
        this._stage = WorkflowStage.Download;
        using var download = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        lock (this._pausing)
        {
            this._download = download;
            this._downloadStartedAt = this._timeProvider.GetTimestamp();
        }

        try
        {
            this.Show(LauncherPhase.Downloading);
            var progress = new DirectProgress<TransferProgress>(transfer =>
            {
                this._transfer = transfer;
                this.Show(LauncherPhase.Downloading);
            });
            var staged = await this._downloader.DownloadAsync(assessment.Plan, progress, download.Token).ConfigureAwait(false);
            this._transfer = null;
            return staged;
        }
        catch (OperationCanceledException) when (download.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            this._paused = assessment;
            this.Show(LauncherPhase.Paused);
            return null;
        }
        finally
        {
            lock (this._pausing)
            {
                this._download = null;
            }
        }
    }

    private void Pause()
    {
        CancellationTokenSource? download;
        lock (this._pausing)
        {
            download = this._timeProvider.GetElapsedTime(this._downloadStartedAt) >= this.PauseGuard ? this._download : null;
        }

        try
        {
            download?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // The download ended in this very moment; there is nothing left to pause.
        }
    }

    // After a failed apply the files are restored and looked at again. Returns null if that fails too.
    [SuppressMessage("Design", "CA1031", Justification = "The failure of the apply is the one to report.")]
    private async Task<Assessment?> RecoverAfterFailedApplyAsync(CancellationToken cancellationToken)
    {
        try
        {
            await this.RequestFullCheckAsync().ConfigureAwait(false);
            await this._applier.RecoverAsync(cancellationToken).ConfigureAwait(false);
            return await this.AssessAsync(forceFull: true, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            this.LogRecoveryFailed(exception);
            return null;
        }
    }

    private async Task RequestFullCheckAsync()
    {
        var state = await this._stateStore.LoadAsync(CancellationToken.None).ConfigureAwait(false);
        await this._stateStore.SaveAsync(state with { FullCheckRequested = true }, CancellationToken.None).ConfigureAwait(false);
    }

    private async Task MarkFullCheckAsync()
    {
        var state = await this._stateStore.LoadAsync(CancellationToken.None).ConfigureAwait(false);
        var checkedState = state with { LastFullCheck = this._timeProvider.GetUtcNow(), FullCheckRequested = false };
        await this._stateStore.SaveAsync(checkedState, CancellationToken.None).ConfigureAwait(false);
    }

    private bool HasGameFiles()
    {
        var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
        return Directory.Exists(this._layout.GameDirectory)
            && Directory.EnumerateFiles(this._layout.GameDirectory, "*", options).Any();
    }

    private void ProbeServer()
    {
        if (this._manifest is { } manifest)
        {
            _ = this.ProbeAsync(manifest.Manifest.Server, Interlocked.Increment(ref this._probe));
        }
    }

    // Runs beside the operations: the answer never holds up the player, and a late one never replaces a newer one.
    [SuppressMessage("Design", "CA1031", Justification = "The state of the server is only shown; nothing depends on it.")]
    private async Task ProbeAsync(ServerEndpoint server, int number)
    {
        try
        {
            var status = await this._serverProbe.GetAsync(server, this._lifetime.Token).ConfigureAwait(false);
            this._publisher.Update(snapshot =>
            {
                if (number != Volatile.Read(ref this._probe))
                {
                    return snapshot;
                }

                this._server = status;
                return snapshot with { Server = status };
            });
        }
        catch (Exception exception)
        {
            this.LogProbeFailed(exception);
        }
    }

    private void Show(LauncherPhase phase, LauncherMessage? message = null, ScanProgress? scan = null)
    {
        var manifest = this._manifest?.Manifest;
        var action = ActionOf(phase);
        var transferring = phase is LauncherPhase.Downloading or LauncherPhase.Paused;
        var targetVersion = transferring || phase == LauncherPhase.Applying;
        long? installSize = phase == LauncherPhase.NotInstalled
            ? manifest?.Files.DistinctBy(file => file.Object.PackedSha256).Sum(file => file.Object.PackedSize)
            : null;

        // The window compares the target with the installed version, to tell an update from a repair.
        if (message is null && phase == LauncherPhase.UpdateAvailable && manifest is not null)
        {
            message = new LauncherMessage(LauncherErrorCode.None, manifest.Version, null);
        }

        this._publisher.Update(previous => new LauncherSnapshot(
            phase,
            action,
            action != PrimaryAction.None,
            transferring ? this._transfer : null,
            scan,
            this._server,
            targetVersion ? manifest?.Version : this._installedVersion,
            previous.LauncherVersion,
            installSize,
            this._repaired,
            this._extraFiles,
            this._blockedProcesses,
            message)
        {
            Apply = phase == LauncherPhase.Applying ? this._apply : null,
            Client = manifest?.Client,
            GameServer = manifest?.Server,
        });
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The launcher failed at the step {Stage}.")]
    private partial void LogFailed(WorkflowStage stage, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "The files could not be applied.")]
    private partial void LogApplyFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "The installation could not be recovered after the failed apply.")]
    private partial void LogRecoveryFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "The game ended with the code {ExitCode}.")]
    private partial void LogGameEnded(int exitCode);

    [LoggerMessage(Level = LogLevel.Information, Message = "The extra file {Path} is already gone.")]
    private partial void LogAlreadyGone(string path);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The state of the server could not be asked.")]
    private partial void LogProbeFailed(Exception exception);

    // What a scan found, and the installation it was compared with.
    private sealed record Assessment(UpdatePlan Plan, LocalIndex? Index, ScanMode Mode);

    // Reports on the thread of the caller, so that the progress arrives in order and never after the operation.
    private sealed class DirectProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }
}
