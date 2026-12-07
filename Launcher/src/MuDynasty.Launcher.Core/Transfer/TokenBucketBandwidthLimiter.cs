// <copyright file="TokenBucketBandwidthLimiter.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

/// <summary>A token bucket which holds at most a tenth of a second of the limit.</summary>
/// <remarks>
/// Bytes may be taken while the bucket is not in debt, so a chunk larger than the bucket passes and the following
/// ones wait for it. Waits are short, so that a changed limit applies at once.
/// </remarks>
internal sealed class TokenBucketBandwidthLimiter : IBandwidthLimiter
{
    private const double BurstSeconds = 0.1;

    private static readonly TimeSpan MaxWait = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan MinWait = TimeSpan.FromMilliseconds(1);

    private readonly TimeProvider _timeProvider;
    private readonly Lock _lock = new();
    private long? _maxBytesPerSecond;
    private double _tokens;
    private long _refilledAt;

    /// <summary>Initializes a new instance of the <see cref="TokenBucketBandwidthLimiter"/> class.</summary>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="maxBytesPerSecond">The first limit, if any.</param>
    public TokenBucketBandwidthLimiter(TimeProvider timeProvider, long? maxBytesPerSecond = null)
    {
        this._timeProvider = timeProvider;
        this.MaxBytesPerSecond = maxBytesPerSecond;
    }

    /// <inheritdoc />
    public long? MaxBytesPerSecond
    {
        get
        {
            lock (this._lock)
            {
                return this._maxBytesPerSecond;
            }
        }

        set
        {
            if (value is <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "A limit is positive; no limit is null.");
            }

            lock (this._lock)
            {
                // What passed so far is counted with the old limit.
                this.Refill();
                this._maxBytesPerSecond = value;
            }
        }
    }

    /// <inheritdoc />
    public async ValueTask WaitAsync(int bytes, CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            TimeSpan wait;
            lock (this._lock)
            {
                this.Refill();
                if (this._maxBytesPerSecond is not { } limit)
                {
                    return;
                }

                if (this._tokens >= 0)
                {
                    this._tokens -= bytes;
                    return;
                }

                var needed = TimeSpan.FromSeconds(-this._tokens / limit);
                wait = TimeSpan.FromTicks(Math.Clamp(needed.Ticks, MinWait.Ticks, MaxWait.Ticks));
            }

            await Task.Delay(wait, this._timeProvider, cancellationToken).ConfigureAwait(false);
        }
    }

    private void Refill()
    {
        var now = this._timeProvider.GetTimestamp();
        if (this._maxBytesPerSecond is { } limit)
        {
            var elapsed = this._timeProvider.GetElapsedTime(this._refilledAt, now).TotalSeconds;
            this._tokens = Math.Min(this._tokens + (elapsed * limit), limit * BurstSeconds);
        }
        else
        {
            this._tokens = 0;
        }

        this._refilledAt = now;
    }
}
