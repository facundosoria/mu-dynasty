// <copyright file="FakeLauncherWorkflow.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.DesignTime;

using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>
/// The engine of the demo mode: it walks through the phases with believable data and never touches a file or
/// the network.
/// </summary>
public sealed class FakeLauncherWorkflow : ILauncherWorkflow, IDisposable
{
    /// <summary>The time between two steps of the simulation; the real engine raises at most 10 events per second.</summary>
    public static readonly TimeSpan Step = TimeSpan.FromMilliseconds(100);

    private const double DownloadSeconds = 30;
    private const double ShortPhaseSeconds = 1.5;
    private const double VerifySeconds = 3;
    private const double PlaySeconds = 4;

    private readonly object _gate = new();
    private readonly bool _pinned;
    private readonly ITimer? _timer;
    private LauncherSnapshot _current;
    private double _elapsed;
    private double _share;
    private int _repaired;

    /// <summary>Initializes a new instance of the <see cref="FakeLauncherWorkflow"/> class.</summary>
    /// <param name="clock">The clock which drives the simulation; <see langword="null"/> leaves it to <see cref="Advance"/>.</param>
    /// <param name="pinned">A phase to start in and stay in; only its download keeps moving.</param>
    public FakeLauncherWorkflow(TimeProvider? clock = null, LauncherPhase? pinned = null)
    {
        this._pinned = pinned is not null;
        this._current = DemoScenarios.For(pinned ?? LauncherPhase.Starting);
        this._share = this._current.Transfer is { } transfer ? (double)transfer.BytesDone / transfer.BytesTotal : 0;
        this._timer = clock?.CreateTimer(_ => this.Advance(Step), null, Step, Step);
    }

    /// <inheritdoc />
    public event EventHandler<LauncherSnapshot>? SnapshotChanged;

    /// <inheritdoc />
    public LauncherSnapshot Current
    {
        get
        {
            lock (this._gate)
            {
                return this._current;
            }
        }
    }

    /// <summary>Gets the last speed limit which was set.</summary>
    public long? BandwidthLimit { get; private set; }

    /// <summary>Shows a snapshot, as the hidden phase selector does.</summary>
    /// <param name="snapshot">The snapshot.</param>
    public void Show(LauncherSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        lock (this._gate)
        {
            this._current = snapshot;
            this._elapsed = 0;
            if (snapshot.Transfer is { BytesTotal: > 0 } transfer)
            {
                this._share = (double)transfer.BytesDone / transfer.BytesTotal;
            }
        }

        this.SnapshotChanged?.Invoke(this, snapshot);
    }

    /// <summary>Moves the simulation forward.</summary>
    /// <param name="time">How much time passed.</param>
    public void Advance(TimeSpan time)
    {
        LauncherSnapshot? next;
        lock (this._gate)
        {
            this._elapsed += time.TotalSeconds;
            next = this.NextSnapshot(time.TotalSeconds);
        }

        if (next is not null)
        {
            this.Show(next, restart: next.Phase != this.Current.Phase);
        }
    }

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!this._pinned)
        {
            this.Show(DemoScenarios.For(LauncherPhase.CheckingVersion));
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task ExecutePrimaryActionAsync(CancellationToken cancellationToken)
    {
        var current = this.Current;
        if (!current.ActionEnabled)
        {
            return Task.CompletedTask;
        }

        switch (current.Action)
        {
            case PrimaryAction.Install:
            case PrimaryAction.Update:
                this.Show(DemoScenarios.For(LauncherPhase.Downloading) with { Transfer = DemoScenarios.Transfer(0) });
                break;
            case PrimaryAction.Pause:
                this.Show(DemoScenarios.For(LauncherPhase.Paused) with { Transfer = DemoScenarios.Transfer(this._share) });
                break;
            case PrimaryAction.Resume:
                this.Show(DemoScenarios.For(LauncherPhase.Downloading) with { Transfer = DemoScenarios.Transfer(this._share) });
                break;
            case PrimaryAction.Play:
                this.Show(DemoScenarios.For(LauncherPhase.Playing));
                break;
            case PrimaryAction.Retry:
            case PrimaryAction.UpdateLauncher:
                this.Show(DemoScenarios.For(LauncherPhase.CheckingVersion));
                break;
            default:
                break;
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task RepairAsync(CancellationToken cancellationToken)
    {
        this._repaired = 3;
        this.Show(DemoScenarios.For(LauncherPhase.VerifyingFiles));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task IsolateExtraFilesAsync(CancellationToken cancellationToken) => this.DeleteExtraFilesAsync(
        this.Current.ExtraFiles
            .Where(finding => finding.Action is ExtraFileAction.Block or ExtraFileAction.Quarantine
                && finding.Reason != ExtraFileReason.CaseSensitiveDirectory)
            .ToList(),
        cancellationToken);

    /// <inheritdoc />
    public Task DeleteExtraFilesAsync(IReadOnlyList<ExtraFileFinding> findings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(findings);
        var current = this.Current;
        var left = current.ExtraFiles.Except(findings).ToList();
        var blocked = left.Any(finding => finding.Action is ExtraFileAction.Block or ExtraFileAction.Quarantine);
        var next = blocked ? current : DemoScenarios.For(LauncherPhase.Ready);
        this.Show(next with { ExtraFiles = left });
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void SetBandwidthLimit(long? bytesPerSecond) => this.BandwidthLimit = bytesPerSecond;

    /// <inheritdoc />
    public void Dispose() => this._timer?.Dispose();

    private void Show(LauncherSnapshot snapshot, bool restart)
    {
        var elapsed = this._elapsed;
        this.Show(snapshot);
        if (!restart)
        {
            this._elapsed = elapsed;
        }
    }

    // Called with the lock held. Returns the snapshot after a step, or null when nothing changes.
    private LauncherSnapshot? NextSnapshot(double seconds)
    {
        var current = this._current;
        if (current.Phase == LauncherPhase.Downloading)
        {
            this._share += seconds / DownloadSeconds;
            if (this._share >= 1)
            {
                if (!this._pinned)
                {
                    return DemoScenarios.For(LauncherPhase.Applying);
                }

                this._share = 0;
            }

            return current with { Transfer = DemoScenarios.Transfer(this._share) };
        }

        if (this._pinned)
        {
            return null;
        }

        switch (current.Phase)
        {
            case LauncherPhase.Starting when this._elapsed >= ShortPhaseSeconds:
                return DemoScenarios.For(LauncherPhase.CheckingVersion);
            case LauncherPhase.CheckingVersion when this._elapsed >= ShortPhaseSeconds:
                return DemoScenarios.For(LauncherPhase.NotInstalled);
            case LauncherPhase.Applying when this._elapsed >= ShortPhaseSeconds:
                return DemoScenarios.For(LauncherPhase.VerifyingFiles);
            case LauncherPhase.Playing when this._elapsed >= PlaySeconds:
                return DemoScenarios.For(LauncherPhase.Ready);
            case LauncherPhase.VerifyingFiles when this._elapsed >= VerifySeconds:
                var repaired = this._repaired;
                this._repaired = 0;
                return DemoScenarios.For(LauncherPhase.Ready) with { RepairedFiles = repaired };
            case LauncherPhase.VerifyingFiles when current.Scan is { } scan:
                var done = (int)(scan.FilesTotal * Math.Min(1, this._elapsed / VerifySeconds));
                return current with { Scan = scan with { FilesDone = done } };
            default:
                return null;
        }
    }
}
