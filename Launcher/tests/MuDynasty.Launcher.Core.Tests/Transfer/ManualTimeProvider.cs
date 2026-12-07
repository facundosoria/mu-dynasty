// <copyright file="ManualTimeProvider.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Transfer;

/// <summary>A clock whose timers fire only when it advances, so that waiting takes no real time.</summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    private readonly Queue<(TimeSpan Due, Action Fire)> _timers = new();
    private long _ticks;

    /// <summary>Initializes a new instance of the <see cref="ManualTimeProvider"/> class.</summary>
    /// <param name="autoAdvance">Whether a new timer moves the clock and fires at once.</param>
    public ManualTimeProvider(bool autoAdvance = true)
    {
        this.AutoAdvance = autoAdvance;
    }

    /// <summary>Gets a value indicating whether timers fire at once.</summary>
    public bool AutoAdvance { get; }

    /// <summary>Gets the time which passed.</summary>
    public TimeSpan Elapsed => TimeSpan.FromTicks(Interlocked.Read(ref this._ticks));

    /// <summary>Gets the number of waiting timers.</summary>
    public int Waiting
    {
        get
        {
            lock (this._timers)
            {
                return this._timers.Count;
            }
        }
    }

    /// <inheritdoc />
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <inheritdoc />
    public override long GetTimestamp() => Interlocked.Read(ref this._ticks);

    /// <summary>Moves the clock.</summary>
    /// <param name="duration">How far.</param>
    public void Advance(TimeSpan duration) => Interlocked.Add(ref this._ticks, duration.Ticks);

    /// <summary>Moves the clock to the oldest timer and fires it.</summary>
    public void FireNext()
    {
        (TimeSpan Due, Action Fire) timer;
        lock (this._timers)
        {
            timer = this._timers.Dequeue();
        }

        this.Advance(timer.Due);
        timer.Fire();
    }

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        lock (this._timers)
        {
            this._timers.Enqueue((dueTime, () => callback(state)));
        }

        if (this.AutoAdvance)
        {
            ThreadPool.QueueUserWorkItem(_ => this.FireNext());
        }

        return new IdleTimer();
    }

    private sealed class IdleTimer : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
