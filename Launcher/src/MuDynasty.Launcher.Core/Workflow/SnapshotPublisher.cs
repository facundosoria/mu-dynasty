// <copyright file="SnapshotPublisher.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Workflow;

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

/// <summary>
/// Holds the current snapshot and announces changes at most once per <see cref="Interval"/>. Changes in between
/// are joined, and the last state is always announced.
/// </summary>
internal sealed partial class SnapshotPublisher : IDisposable
{
    /// <summary>The shortest time between two announcements.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100);

    private readonly Lock _state = new();
    private readonly Lock _announcing = new();
    private readonly TimeProvider _timeProvider;
    private readonly Action<LauncherSnapshot> _announce;
    private readonly ILogger _logger;
    private readonly ITimer _timer;
    private LauncherSnapshot _current;
    private long? _announcedAt;
    private bool _scheduled;
    private bool _pending;
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="SnapshotPublisher"/> class.</summary>
    /// <param name="initial">The first snapshot.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="announce">Receives the announced snapshots.</param>
    /// <param name="logger">The logger.</param>
    public SnapshotPublisher(LauncherSnapshot initial, TimeProvider timeProvider, Action<LauncherSnapshot> announce, ILogger logger)
    {
        this._current = initial;
        this._timeProvider = timeProvider;
        this._announce = announce;
        this._logger = logger;
        this._timer = timeProvider.CreateTimer(_ => this.OnTimer(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Gets the latest snapshot, announced or not.</summary>
    public LauncherSnapshot Current
    {
        get
        {
            lock (this._state)
            {
                return this._current;
            }
        }
    }

    /// <summary>Replaces the snapshot.</summary>
    /// <param name="change">Makes the new snapshot from the latest one.</param>
    public void Update(Func<LauncherSnapshot, LauncherSnapshot> change)
    {
        lock (this._state)
        {
            this._current = change(this._current);
            this._pending = true;
            if (this._disposed || this._scheduled)
            {
                return;
            }

            var wait = this._announcedAt is { } last
                ? Interval - this._timeProvider.GetElapsedTime(last)
                : TimeSpan.Zero;
            if (wait > TimeSpan.Zero)
            {
                this._scheduled = true;
                this._timer.Change(wait, Timeout.InfiniteTimeSpan);
                return;
            }
        }

        this.Announce();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (this._state)
        {
            this._disposed = true;
        }

        this._timer.Dispose();
    }

    private void OnTimer()
    {
        lock (this._state)
        {
            this._scheduled = false;
        }

        this.Announce();
    }

    // One announcement at a time, each with the latest state, so that an older one never arrives after a newer one.
    [SuppressMessage("Design", "CA1031", Justification = "A listener which fails must not stop the update.")]
    private void Announce()
    {
        lock (this._announcing)
        {
            LauncherSnapshot snapshot;
            lock (this._state)
            {
                if (!this._pending || this._disposed)
                {
                    return;
                }

                this._pending = false;
                this._announcedAt = this._timeProvider.GetTimestamp();
                snapshot = this._current;
            }

            try
            {
                this._announce(snapshot);
            }
            catch (Exception exception)
            {
                this.LogListenerFailed(exception);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "A listener of the snapshots failed.")]
    private partial void LogListenerFailed(Exception exception);
}
