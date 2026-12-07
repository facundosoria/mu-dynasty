// <copyright file="SnapshotPublisherTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Workflow;

using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>Changes are announced at most ten times a second, and the last one always arrives.</summary>
[TestFixture]
public class SnapshotPublisherTests
{
    private static readonly LauncherSnapshot Initial = new(
        LauncherPhase.Downloading,
        PrimaryAction.Pause,
        true,
        null,
        null,
        new ServerStatus(ServerAvailability.Unknown, null),
        null,
        "0.1.0",
        null,
        0,
        [],
        [],
        null);

    /// <summary>Many changes give few announcements, in order, ending with the latest.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task LimitsTheAnnouncementsAsync()
    {
        var announced = new ConcurrentQueue<int>();
        using var publisher = new SnapshotPublisher(Initial, TimeProvider.System, s => announced.Enqueue(s.RepairedFiles), NullLogger.Instance);
        var watch = Stopwatch.StartNew();
        var last = 0;
        while (watch.Elapsed < TimeSpan.FromMilliseconds(550))
        {
            var number = ++last;
            publisher.Update(snapshot => snapshot with { RepairedFiles = number });
            await Task.Delay(1).ConfigureAwait(false);
        }

        Assert.That(publisher.Current.RepairedFiles, Is.EqualTo(last), "the current snapshot is never behind");
        await Task.Delay(SnapshotPublisher.Interval * 3).ConfigureAwait(false);
        var elapsed = watch.Elapsed;

        Assert.That(announced.Last(), Is.EqualTo(last));
        Assert.That(announced, Is.Ordered);
        Assert.That(announced, Has.Count.LessThanOrEqualTo((int)(elapsed / SnapshotPublisher.Interval) + 1));
        Assert.That(announced, Has.Count.GreaterThan(1));
    }

    /// <summary>A listener which throws does not stop later announcements.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SurvivesAFailingListenerAsync()
    {
        var count = 0;
        using var publisher = new SnapshotPublisher(
            Initial,
            TimeProvider.System,
            _ =>
            {
                Interlocked.Increment(ref count);
                throw new InvalidOperationException();
            },
            NullLogger.Instance);

        publisher.Update(snapshot => snapshot with { RepairedFiles = 1 });
        publisher.Update(snapshot => snapshot with { RepairedFiles = 2 });
        await Task.Delay(SnapshotPublisher.Interval * 3).ConfigureAwait(false);

        Assert.That(count, Is.EqualTo(2));
    }
}
