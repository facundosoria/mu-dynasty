// <copyright file="SpeedMeter.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

/// <summary>The average speed over the last seconds. Not thread safe.</summary>
internal sealed class SpeedMeter
{
    private static readonly TimeSpan Window = TimeSpan.FromSeconds(5);

    private readonly Queue<(long Timestamp, int Bytes)> _samples = new();
    private readonly TimeProvider _timeProvider;
    private readonly long _startedAt;
    private long _bytesInWindow;

    /// <summary>Initializes a new instance of the <see cref="SpeedMeter"/> class.</summary>
    /// <param name="timeProvider">The clock.</param>
    public SpeedMeter(TimeProvider timeProvider)
    {
        this._timeProvider = timeProvider;
        this._startedAt = timeProvider.GetTimestamp();
    }

    /// <summary>Counts received bytes.</summary>
    /// <param name="bytes">The number of bytes.</param>
    public void Add(int bytes)
    {
        this._samples.Enqueue((this._timeProvider.GetTimestamp(), bytes));
        this._bytesInWindow += bytes;
    }

    /// <summary>Gets the moving average.</summary>
    /// <returns>The bytes per second.</returns>
    public double GetBytesPerSecond()
    {
        var now = this._timeProvider.GetTimestamp();
        while (this._samples.TryPeek(out var oldest) && this._timeProvider.GetElapsedTime(oldest.Timestamp, now) > Window)
        {
            this._bytesInWindow -= this._samples.Dequeue().Bytes;
        }

        var elapsed = this._timeProvider.GetElapsedTime(this._startedAt, now);
        var seconds = Math.Min(elapsed.TotalSeconds, Window.TotalSeconds);
        return seconds > 0 ? this._bytesInWindow / seconds : 0;
    }
}
