// <copyright file="SelfUpdatingWorkflow.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

using MuDynasty.Launcher.App.Resources;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>
/// The workflow of the engine, plus the replacement of the launcher in two ways. "Update launcher" replaces a
/// launcher which is too old to play. A newer release which is not required is downloaded silently, starting while
/// the engine rests, and applied only at rest. That download never runs beside one of the game: a request of the
/// player ends it before the engine gets the request, and it starts again at a later rest. While the launcher is
/// being replaced the window shows the applying phase and ignores every request.
/// </summary>
internal sealed class SelfUpdatingWorkflow : ILauncherWorkflow, IDisposable
{
    private readonly ILauncherWorkflow _inner;
    private readonly ILauncherSelfUpdater _updater;
    private readonly IUpdateNotifier _notifier;
    private readonly RememberingManifestProvider _manifests;

    // Guards the fields below, so that the launcher is never replaced while a request of the player runs.
    private readonly Lock _state = new();

    // Cancelled when the optional update has to give way to the required one, or the application ends. It is not
    // disposed: it holds no timer, and the update which listens to it may still run.
    private readonly CancellationTokenSource _lifetime = new();
    private CancellationTokenSource? _optional;

    // Whether the latest optional update has its package and only waits to restart, which no request has to end.
    private bool _optionalDownloaded;
    private TaskCompletionSource? _requestEnded;
    private LauncherSnapshot? _updating;
    private int _requests;
    private bool _optionalSettled;

    /// <summary>Initializes a new instance of the <see cref="SelfUpdatingWorkflow"/> class.</summary>
    /// <param name="inner">The workflow of the engine.</param>
    /// <param name="updater">The self update.</param>
    /// <param name="notifier">Tells the player about a failure.</param>
    /// <param name="manifests">The source of manifests of the engine.</param>
    public SelfUpdatingWorkflow(
        ILauncherWorkflow inner, ILauncherSelfUpdater updater, IUpdateNotifier notifier, RememberingManifestProvider manifests)
    {
        ArgumentNullException.ThrowIfNull(inner);
        this._inner = inner;
        this._updater = updater;
        this._notifier = notifier;
        this._manifests = manifests;
        inner.SnapshotChanged += this.OnInnerChanged;
    }

    /// <inheritdoc />
    public event EventHandler<LauncherSnapshot>? SnapshotChanged;

    /// <inheritdoc />
    public LauncherSnapshot Current => Volatile.Read(ref this._updating) ?? this._inner.Current;

    /// <summary>Gets the latest optional update; it is complete when nothing of it runs.</summary>
    internal Task OptionalUpdate { get; private set; } = Task.CompletedTask;

    private bool IsUpdating => Volatile.Read(ref this._updating) is not null;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
        => this.ForwardAsync(() => this._inner.StartAsync(cancellationToken), cancellationToken);

    /// <inheritdoc />
    public Task ExecutePrimaryActionAsync(CancellationToken cancellationToken)
    {
        var current = this._inner.Current;
        return current is { Action: PrimaryAction.UpdateLauncher, ActionEnabled: true }
            ? this.UpdateLauncherAsync(current, cancellationToken)
            : this.ForwardAsync(() => this._inner.ExecutePrimaryActionAsync(cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task RepairAsync(CancellationToken cancellationToken)
        => this.ForwardAsync(() => this._inner.RepairAsync(cancellationToken), cancellationToken);

    /// <inheritdoc />
    public Task IsolateExtraFilesAsync(CancellationToken cancellationToken)
        => this.ForwardAsync(() => this._inner.IsolateExtraFilesAsync(cancellationToken), cancellationToken);

    /// <inheritdoc />
    public Task DeleteExtraFilesAsync(IReadOnlyList<ExtraFileFinding> findings, CancellationToken cancellationToken)
        => this.ForwardAsync(() => this._inner.DeleteExtraFilesAsync(findings, cancellationToken), cancellationToken);

    /// <inheritdoc />
    public void SetBandwidthLimit(long? bytesPerSecond) => this._inner.SetBandwidthLimit(bytesPerSecond);

    /// <inheritdoc />
    public void Dispose()
    {
        this._lifetime.Cancel();
        this._inner.SnapshotChanged -= this.OnInnerChanged;
    }

    private static string Explain(LauncherUpdateStatus status) => status switch
    {
        LauncherUpdateStatus.Rejected => Strings.LauncherUpdateRejected,
        LauncherUpdateStatus.NotInstalled => Strings.LauncherUpdateNotInstalled,
        LauncherUpdateStatus.UpToDate => Strings.LauncherUpdateNotPublished,
        _ => Strings.LauncherUpdateFailed,
    };

    // No download, check, installation or game: nothing which a restart would break.
    private static bool IsResting(LauncherSnapshot snapshot)
        => snapshot.Phase is LauncherPhase.Ready or LauncherPhase.NotInstalled or LauncherPhase.UpdateAvailable
            or LauncherPhase.Error;

    private static LauncherSnapshot Busy(LauncherSnapshot snapshot) => snapshot with
    {
        Phase = LauncherPhase.Applying,
        Action = PrimaryAction.None,
        ActionEnabled = false,
        Message = null,
    };

    // A request may check or download the files of the game, so an optional download has to end first. None starts
    // while a request runs.
    private async Task ForwardAsync(Func<Task> request, CancellationToken cancellationToken)
    {
        CancellationTokenSource? download;
        Task pending;
        lock (this._state)
        {
            if (this.IsUpdating)
            {
                return;
            }

            this._requests++;
            pending = this.OptionalUpdate;
            download = pending.IsCompleted || this._optionalDownloaded ? null : this._optional;
        }

        try
        {
            if (download is not null)
            {
                await download.CancelAsync().ConfigureAwait(false);

                // However it ends, that is not the concern of the player.
                await pending.WaitAsync(cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                cancellationToken.ThrowIfCancellationRequested();
            }

            await request().ConfigureAwait(false);
        }
        finally
        {
            lock (this._state)
            {
                this._requests--;

                // A downloaded update looks again whether it may be applied now.
                this._requestEnded?.TrySetResult();
                this._requestEnded = null;
            }

            this.StartOptionalUpdate();
        }
    }

    private void StartOptionalUpdate()
    {
        lock (this._state)
        {
            if (this._lifetime.IsCancellationRequested
                || this._optionalSettled
                || !this.OptionalUpdate.IsCompleted
                || this._requests > 0
                || this.IsUpdating
                || !IsResting(this._inner.Current)
                || this._manifests.Latest is not { } manifest)
            {
                return;
            }

            // Not disposed, like the source of the lifetime.
            var optional = CancellationTokenSource.CreateLinkedTokenSource(this._lifetime.Token);
            this._optional = optional;
            this._optionalDownloaded = false;
            this.OptionalUpdate = Task.Run(() => this.UpdateQuietlyAsync(manifest, optional.Token), CancellationToken.None);
        }
    }

    private async Task UpdateQuietlyAsync(VerifiedManifest manifest, CancellationToken cancellationToken)
    {
        var claimed = false;
        async Task<VerifiedManifest?> ClaimAsync(CancellationToken token)
        {
            var latest = await this.ClaimRestartAsync(token).ConfigureAwait(false);
            claimed = true;
            return latest;
        }

        var status = LauncherUpdateStatus.Postponed;
        try
        {
            status = await this._updater.UpdateQuietlyAsync(manifest, ClaimAsync, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The required update takes over, or the application ends.
        }

        lock (this._state)
        {
            // One answer per start of the launcher; GitHub limits how often a feed may be asked.
            this._optionalSettled |= !cancellationToken.IsCancellationRequested && status != LauncherUpdateStatus.Postponed;
        }

        // The launcher is not replaced after all: the player goes on.
        if (claimed && status != LauncherUpdateStatus.Restarting)
        {
            this.Release();
        }
    }

    // Waits until the engine rests, then shuts out every request and shows that the launcher is being replaced.
    private async Task<VerifiedManifest?> ClaimRestartAsync(CancellationToken cancellationToken)
    {
        lock (this._state)
        {
            this._optionalDownloaded = true;
        }

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Task requestEnded;
            LauncherSnapshot? busy = null;
            lock (this._state)
            {
                var current = this._inner.Current;
                if (this._requests == 0 && !this.IsUpdating && IsResting(current))
                {
                    busy = Busy(current);
                    Volatile.Write(ref this._updating, busy);
                }

                // The engine only leaves a phase within a request, so the end of one is the moment to look again.
                this._requestEnded ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                requestEnded = this._requestEnded.Task;
            }

            if (busy is not null)
            {
                this.SnapshotChanged?.Invoke(this, busy);
                return this._manifests.Latest;
            }

            await requestEnded.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private void Release()
    {
        Volatile.Write(ref this._updating, null);
        this.SnapshotChanged?.Invoke(this, this._inner.Current);
    }

    private async Task UpdateLauncherAsync(LauncherSnapshot outdated, CancellationToken cancellationToken)
    {
        var busy = Busy(outdated);
        CancellationTokenSource? optional;
        Task pending;
        lock (this._state)
        {
            // A second click which arrives at the same time finds the update running.
            if (this.IsUpdating)
            {
                return;
            }

            Volatile.Write(ref this._updating, busy);
            optional = this._optional;
            pending = this.OptionalUpdate;
        }

        var status = LauncherUpdateStatus.Failed;
        try
        {
            this.SnapshotChanged?.Invoke(this, busy);

            // An optional download may still hold the folder of the packages.
            if (optional is not null)
            {
                await optional.CancelAsync().ConfigureAwait(false);
            }

            await pending.ConfigureAwait(false);
            status = await Task.Run(() => this._updater.UpdateAsync(cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            // After "Restarting" this process ends; the window keeps showing that it works until then.
            if (status != LauncherUpdateStatus.Restarting)
            {
                this.Release();
            }
        }

        if (status == LauncherUpdateStatus.Restarting)
        {
            return;
        }

        this._notifier.Notify(Explain(status));

        // The version is asked again: the publication may have changed in the meantime.
        await this.ForwardAsync(() => this._inner.ExecutePrimaryActionAsync(cancellationToken), cancellationToken)
            .ConfigureAwait(false);
    }

    private void OnInnerChanged(object? sender, LauncherSnapshot snapshot)
    {
        if (!this.IsUpdating)
        {
            this.SnapshotChanged?.Invoke(this, snapshot);
        }
    }
}
