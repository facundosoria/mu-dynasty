// <copyright file="TransferPartsTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Transfer;

using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Transfer;

/// <summary>Checks the speed limit, the progress numbers and the smaller parts of the download.</summary>
[TestFixture]
public class TransferPartsTests
{
    /// <summary>Without a limit nothing waits.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NoLimitDoesNotWaitAsync()
    {
        var time = new ManualTimeProvider();
        var limiter = new TokenBucketBandwidthLimiter(time);

        await limiter.WaitAsync(int.MaxValue, CancellationToken.None).ConfigureAwait(false);
        await limiter.WaitAsync(int.MaxValue, CancellationToken.None).ConfigureAwait(false);

        Assert.That(time.Elapsed, Is.EqualTo(TimeSpan.Zero));
    }

    /// <summary>The limit sets the average speed.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task HoldsTheAverageSpeedAsync()
    {
        var time = new ManualTimeProvider();
        var limiter = new TokenBucketBandwidthLimiter(time, 1000);

        for (var chunk = 0; chunk < 11; chunk++)
        {
            await limiter.WaitAsync(500, CancellationToken.None).ConfigureAwait(false);
        }

        // The first chunk passes at once, each further one pays for the one before.
        Assert.That(time.Elapsed.TotalSeconds, Is.EqualTo(5).Within(0.05));
    }

    /// <summary>An idle limiter saves only a tenth of a second.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task LimitsTheBurstAfterAPauseAsync()
    {
        var time = new ManualTimeProvider();
        var limiter = new TokenBucketBandwidthLimiter(time, 1000);
        time.Advance(TimeSpan.FromHours(1));

        await limiter.WaitAsync(1100, CancellationToken.None).ConfigureAwait(false);
        var before = time.Elapsed;
        await limiter.WaitAsync(1, CancellationToken.None).ConfigureAwait(false);

        Assert.That((time.Elapsed - before).TotalSeconds, Is.EqualTo(1).Within(0.05));
    }

    /// <summary>A changed limit applies to a running wait.</summary>
    /// <param name="newLimit">The new limit.</param>
    /// <returns>The task.</returns>
    [TestCase(null)]
    [TestCase(1_000_000_000L)]
    public async Task AppliesANewLimitAtOnceAsync(long? newLimit)
    {
        var time = new ManualTimeProvider(autoAdvance: false);
        var limiter = new TokenBucketBandwidthLimiter(time, 1);
        await limiter.WaitAsync(1000, CancellationToken.None).ConfigureAwait(false);
        var waiting = limiter.WaitAsync(1, CancellationToken.None).AsTask();
        Assert.That(waiting.IsCompleted, Is.False);

        limiter.MaxBytesPerSecond = newLimit;
        while (!waiting.IsCompleted)
        {
            if (time.Waiting > 0)
            {
                time.FireNext();
            }

            await Task.Yield();
        }

        Assert.That(waiting.IsCompletedSuccessfully, Is.True);
        Assert.That(limiter.MaxBytesPerSecond, Is.EqualTo(newLimit));
        Assert.That(time.Elapsed, Is.LessThan(TimeSpan.FromSeconds(1)));
    }

    /// <summary>A waiting download can be paused.</summary>
    [Test]
    public async Task WaitingCanBeCancelledAsync()
    {
        var limiter = new TokenBucketBandwidthLimiter(new ManualTimeProvider(autoAdvance: false), 1);
        await limiter.WaitAsync(1000, CancellationToken.None).ConfigureAwait(false);
        using var cancellation = new CancellationTokenSource();
        var waiting = limiter.WaitAsync(1, cancellation.Token).AsTask();

        await cancellation.CancelAsync().ConfigureAwait(false);

        await Task.WhenAny(waiting).ConfigureAwait(false);
        Assert.That(waiting.IsCanceled, Is.True);
    }

    /// <summary>A limit is positive.</summary>
    [Test]
    public void RefusesALimitOfZero()
        => Assert.That(() => new TokenBucketBandwidthLimiter(TimeProvider.System, 0), Throws.TypeOf<ArgumentOutOfRangeException>());

    /// <summary>The speed is the average of the last five seconds.</summary>
    [Test]
    public void AveragesTheLastFiveSeconds()
    {
        var time = new ManualTimeProvider();
        var meter = new SpeedMeter(time);
        Assert.That(meter.GetBytesPerSecond(), Is.Zero);

        time.Advance(TimeSpan.FromSeconds(2));
        meter.Add(4000);
        Assert.That(meter.GetBytesPerSecond(), Is.EqualTo(2000));

        time.Advance(TimeSpan.FromSeconds(4));
        meter.Add(1000);
        Assert.That(meter.GetBytesPerSecond(), Is.EqualTo(1000));

        time.Advance(TimeSpan.FromSeconds(2));
        Assert.That(meter.GetBytesPerSecond(), Is.EqualTo(200));
    }

    /// <summary>The progress estimates the remaining time.</summary>
    [Test]
    public void EstimatesTheRemainingTime()
    {
        var time = new ManualTimeProvider();
        var progress = new ListProgress<TransferProgress>();
        var tracker = new TransferTracker([], 3000, progress, time);
        tracker.Flush();
        time.Advance(TimeSpan.FromSeconds(1));
        tracker.Received(1000);

        tracker.SetDownloaded(default, 1000);

        Assert.That(progress.Reports[0].Remaining, Is.Null);
        Assert.That(progress.Reports[^1], Is.EqualTo(new TransferProgress(1000, 3000, 0, 0, 1000, TimeSpan.FromSeconds(2))));
    }

    /// <summary>The waiting time doubles up to eight seconds, with variation.</summary>
    /// <param name="failures">The earlier failures.</param>
    /// <param name="longest">The longest wait in milliseconds.</param>
    [TestCase(0, 250)]
    [TestCase(1, 500)]
    [TestCase(4, 4000)]
    [TestCase(5, 8000)]
    [TestCase(20, 8000)]
    public void BacksOffExponentially(int failures, int longest)
    {
        Assert.That(RetryBackoff.GetDelay(failures, 1).TotalMilliseconds, Is.EqualTo(longest));
        Assert.That(RetryBackoff.GetDelay(failures, 0).TotalMilliseconds, Is.EqualTo(longest / 2.0));
    }

    /// <summary>Ranges are joined when their gap is under 64 KB.</summary>
    [Test]
    public void MergesRanges()
    {
        var gap = ByteRange.MergeGap;

        var merged = ByteRange.Merge([new(0, 10), new(10, 20), new(20 + gap - 1, 20 + gap), new(20 + (2 * gap), 21 + (2 * gap))]);

        Assert.That(merged, Is.EqualTo(new ByteRange[] { new(0, 20 + gap), new(20 + (2 * gap), 21 + (2 * gap)) }));
    }

    /// <summary>The handler leaves redirections to the launcher and limits the connections.</summary>
    [Test]
    public void ConfiguresTheHandler()
    {
        using var handler = LauncherHttp.CreateHandler(new TransferOptions(Parallelism: 3));

        Assert.That(handler.AllowAutoRedirect, Is.False);
        Assert.That(handler.EnableMultipleHttp2Connections, Is.True);
        Assert.That(handler.MaxConnectionsPerServer, Is.EqualTo(3));
    }

    /// <summary>The free space of the temporary drive is known.</summary>
    [Test]
    public void ProbesTheDrive() => Assert.That(new DiskSpaceProbe().GetAvailableBytes(Path.GetTempPath()), Is.GreaterThan(0));
}
