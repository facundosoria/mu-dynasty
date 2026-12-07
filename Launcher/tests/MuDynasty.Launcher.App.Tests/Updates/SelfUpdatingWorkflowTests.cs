// <copyright file="SelfUpdatingWorkflowTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Updates;

using System.Diagnostics.CodeAnalysis;
using Moq;
using MuDynasty.Launcher.App.Resources;
using MuDynasty.Launcher.App.Updates;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;

/// <summary>The button "Update launcher" and the update which is not required.</summary>
[TestFixture]
public class SelfUpdatingWorkflowTests
{
    private Mock<ILauncherWorkflow> _inner = null!;
    private Mock<ILauncherSelfUpdater> _updater = null!;
    private Mock<IUpdateNotifier> _notifier = null!;
    private RememberingManifestProvider _manifests = null!;
    private VerifiedManifest _manifest = null!;

    /// <summary>The launcher is outdated.</summary>
    [SetUp]
    public void SetUp()
    {
        this._inner = new Mock<ILauncherWorkflow>();
        this._updater = new Mock<ILauncherSelfUpdater>();
        this._notifier = new Mock<IUpdateNotifier>();
        this._manifest = new ManifestBuilder().AddFile("Main.exe", "MZ game"u8.ToArray(), FileKind.Executable)
            .WithLauncher("1.0.1")
            .BuildVerified();
        var source = new Mock<IManifestProvider>();
        source.Setup(provider => provider.GetLatestAsync(It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromResult(this._manifest));
        this._manifests = new RememberingManifestProvider(source.Object);
        this.Show(Snapshot(LauncherPhase.LauncherOutdated, PrimaryAction.UpdateLauncher));
    }

    /// <summary>"Update launcher" calls the self update and shows that it works until the restart.</summary>
    [Test]
    public async Task UpdateLauncherRunsTheSelfUpdateAsync()
    {
        this.Answer(LauncherUpdateStatus.Restarting);
        using var workflow = this.Create();
        var shown = new List<LauncherSnapshot>();
        workflow.SnapshotChanged += (_, snapshot) => shown.Add(snapshot);

        await workflow.ExecutePrimaryActionAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            this._updater.Verify(updater => updater.UpdateAsync(It.IsAny<CancellationToken>()), Times.Once);
            this._inner.Verify(inner => inner.ExecutePrimaryActionAsync(It.IsAny<CancellationToken>()), Times.Never);
            this._notifier.Verify(notifier => notifier.Notify(It.IsAny<string>()), Times.Never);
            Assert.That(shown.Single().Phase, Is.EqualTo(LauncherPhase.Applying));
            Assert.That(workflow.Current.ActionEnabled, Is.False);
        });
    }

    /// <summary>A failure is explained, and the engine asks for the version again.</summary>
    /// <param name="status">How the update ended.</param>
    /// <param name="text">The name of the text.</param>
    [TestCase("Rejected", nameof(Strings.LauncherUpdateRejected))]
    [TestCase("Failed", nameof(Strings.LauncherUpdateFailed))]
    [TestCase("NotInstalled", nameof(Strings.LauncherUpdateNotInstalled))]
    [TestCase("UpToDate", nameof(Strings.LauncherUpdateNotPublished))]
    public async Task AFailedUpdateIsExplainedAsync(string status, string text)
    {
        this.Answer(Enum.Parse<LauncherUpdateStatus>(status));
        using var workflow = this.Create();
        var shown = new List<LauncherSnapshot>();
        workflow.SnapshotChanged += (_, snapshot) => shown.Add(snapshot);

        await workflow.ExecutePrimaryActionAsync(CancellationToken.None).ConfigureAwait(false);

        var expected = Strings.ResourceManager.GetString(text, CultureInfo.CurrentUICulture)!;
        Assert.Multiple(() =>
        {
            this._notifier.Verify(notifier => notifier.Notify(expected), Times.Once);
            this._inner.Verify(inner => inner.ExecutePrimaryActionAsync(It.IsAny<CancellationToken>()), Times.Once);
            Assert.That(shown[^1], Is.SameAs(this._inner.Object.Current));
            Assert.That(workflow.Current, Is.SameAs(this._inner.Object.Current));
        });
    }

    /// <summary>While the update runs, nothing else starts and the engine cannot repaint the window.</summary>
    [Test]
    public async Task NothingElseRunsDuringTheUpdateAsync()
    {
        var running = new TaskCompletionSource<LauncherUpdateStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        this._updater.Setup(updater => updater.UpdateAsync(It.IsAny<CancellationToken>())).Returns(running.Task);
        using var workflow = this.Create();
        var update = workflow.ExecutePrimaryActionAsync(CancellationToken.None);
        var shown = new List<LauncherSnapshot>();
        workflow.SnapshotChanged += (_, snapshot) => shown.Add(snapshot);

        await workflow.ExecutePrimaryActionAsync(CancellationToken.None).ConfigureAwait(false);
        await workflow.RepairAsync(CancellationToken.None).ConfigureAwait(false);
        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
        await workflow.IsolateExtraFilesAsync(CancellationToken.None).ConfigureAwait(false);
        await workflow.DeleteExtraFilesAsync([], CancellationToken.None).ConfigureAwait(false);
#pragma warning disable VSTHRD103 // Moq only raises synchronously.
        this._inner.Raise(inner => inner.SnapshotChanged += null, this._inner.Object, this._inner.Object.Current);
#pragma warning restore VSTHRD103

        Assert.Multiple(() =>
        {
            Assert.That(shown.Where(snapshot => snapshot.Phase != LauncherPhase.Applying), Is.Empty);
            this._inner.Verify(inner => inner.RepairAsync(It.IsAny<CancellationToken>()), Times.Never);
            this._inner.Verify(inner => inner.StartAsync(It.IsAny<CancellationToken>()), Times.Never);
        });

        running.SetResult(LauncherUpdateStatus.Restarting);
        await update.ConfigureAwait(false);
        this._updater.Verify(updater => updater.UpdateAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Every other action belongs to the engine, as do its snapshots.</summary>
    [Test]
    public async Task OtherActionsGoToTheEngineAsync()
    {
        this.Show(Snapshot(LauncherPhase.Ready, PrimaryAction.Play));
        using var workflow = this.Create();
        var shown = new List<LauncherSnapshot>();
        workflow.SnapshotChanged += (_, snapshot) => shown.Add(snapshot);

        await workflow.ExecutePrimaryActionAsync(CancellationToken.None).ConfigureAwait(false);
        await workflow.RepairAsync(CancellationToken.None).ConfigureAwait(false);
        workflow.SetBandwidthLimit(10);
#pragma warning disable VSTHRD103 // Moq only raises synchronously.
        this._inner.Raise(inner => inner.SnapshotChanged += null, this._inner.Object, this._inner.Object.Current);
#pragma warning restore VSTHRD103

        Assert.Multiple(() =>
        {
            this._inner.Verify(inner => inner.ExecutePrimaryActionAsync(It.IsAny<CancellationToken>()), Times.Once);
            this._inner.Verify(inner => inner.RepairAsync(It.IsAny<CancellationToken>()), Times.Once);
            this._inner.Verify(inner => inner.SetBandwidthLimit(10), Times.Once);
            this._updater.Verify(updater => updater.UpdateAsync(It.IsAny<CancellationToken>()), Times.Never);
            Assert.That(shown, Has.Count.EqualTo(1));
        });
    }

    /// <summary>At rest a newer release is installed without a click, and then every request is ignored.</summary>
    /// <param name="phase">The resting phase.</param>
    [TestCase("Ready")]
    [TestCase("NotInstalled")]
    [TestCase("UpdateAvailable")]
    [TestCase("Error")]
    public async Task AtRestTheOptionalUpdateIsAppliedAsync(string phase)
    {
        await this.RestAsync(Enum.Parse<LauncherPhase>(phase)).ConfigureAwait(false);
        var (downloaded, claimed) = this.HoldQuietUpdate();
        using var workflow = this.Create();
        var shown = new List<LauncherSnapshot>();
        workflow.SnapshotChanged += (_, snapshot) => shown.Add(snapshot);

        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
        downloaded.SetResult();
        await workflow.OptionalUpdate.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
        await workflow.ExecutePrimaryActionAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(claimed.Task.IsCompletedSuccessfully, Is.True);
            Assert.That(shown.Single().Phase, Is.EqualTo(LauncherPhase.Applying));
            Assert.That(workflow.Current.ActionEnabled, Is.False);
            this._inner.Verify(inner => inner.ExecutePrimaryActionAsync(It.IsAny<CancellationToken>()), Times.Never);
            this._notifier.Verify(notifier => notifier.Notify(It.IsAny<string>()), Times.Never);
        });
    }

    /// <summary>A request which downloads or checks ends the optional download before the engine gets it.</summary>
    /// <param name="request">What the player asks for.</param>
    [TestCase("Update")]
    [TestCase("Play")]
    [TestCase("Repair")]
    [TestCase("Isolate")]
    [TestCase("Delete")]
    public async Task ARequestEndsTheOptionalDownloadFirstAsync(string request)
    {
        await this.RestAsync(request == "Update" ? LauncherPhase.UpdateAvailable : LauncherPhase.Ready).ConfigureAwait(false);
        var downloads = new Downloads(this._updater);
        var besideTheRequest = -1;
        Task RunAsync()
        {
            besideTheRequest = downloads.Running;
            return Task.CompletedTask;
        }

        this._inner.Setup(inner => inner.ExecutePrimaryActionAsync(It.IsAny<CancellationToken>())).Returns(RunAsync);
        this._inner.Setup(inner => inner.RepairAsync(It.IsAny<CancellationToken>())).Returns(RunAsync);
        this._inner.Setup(inner => inner.IsolateExtraFilesAsync(It.IsAny<CancellationToken>())).Returns(RunAsync);
        this._inner
            .Setup(inner => inner.DeleteExtraFilesAsync(It.IsAny<IReadOnlyList<ExtraFileFinding>>(), It.IsAny<CancellationToken>()))
            .Returns(RunAsync);
        using var workflow = this.Create();
        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
        await downloads.StartedAsync(1).ConfigureAwait(false);

        var running = request switch
        {
            "Repair" => workflow.RepairAsync(CancellationToken.None),
            "Isolate" => workflow.IsolateExtraFilesAsync(CancellationToken.None),
            "Delete" => workflow.DeleteExtraFilesAsync([], CancellationToken.None),
            _ => workflow.ExecutePrimaryActionAsync(CancellationToken.None),
        };

        // The download gets the cancellation and still needs a moment to let go of the connection.
        await downloads.CancelledAsync().ConfigureAwait(false);
        await Task.Delay(100).ConfigureAwait(false);
        Assert.That(besideTheRequest, Is.EqualTo(-1), "The engine waits for the end of the download.");

        downloads.LetGo();
        await running.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
        await downloads.StartedAsync(2).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(besideTheRequest, Is.Zero);
            Assert.That(downloads.Running, Is.EqualTo(1), "It starts again at the next rest.");
        });
        downloads.LetGo();
    }

    /// <summary>No optional download starts beside a request, nor while the download of the game is paused.</summary>
    [SuppressMessage("Usage", "VSTHRD003", Justification = "The test ends this task.")]
    [Test]
    public async Task NoOptionalDownloadStartsBesideTheDownloadOfTheGameAsync()
    {
        await this.RestAsync(LauncherPhase.UpdateAvailable).ConfigureAwait(false);
        var downloads = new Downloads(this._updater);
        var game = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        this._inner.Setup(inner => inner.ExecutePrimaryActionAsync(It.IsAny<CancellationToken>())).Returns(() =>
        {
            this.Show(Snapshot(LauncherPhase.Downloading, PrimaryAction.Pause));
            return game.Task;
        });
        using var workflow = this.Create();
        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
        await downloads.StartedAsync(1).ConfigureAwait(false);
        downloads.LetGo();
        await workflow.OptionalUpdate.ConfigureAwait(false);
        var update = workflow.ExecutePrimaryActionAsync(CancellationToken.None);

        // A second request ends while the first one still downloads.
        this._inner.Setup(inner => inner.RepairAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        this.Show(Snapshot(LauncherPhase.Ready, PrimaryAction.Play));
        await workflow.RepairAsync(CancellationToken.None).ConfigureAwait(false);
        Assert.That(workflow.OptionalUpdate.IsCompleted, Is.True);

        this.Show(Snapshot(LauncherPhase.Paused, PrimaryAction.Resume));
        game.SetResult();
        await update.ConfigureAwait(false);
        Assert.That(workflow.OptionalUpdate.IsCompleted, Is.True);
        this.VerifyQuietUpdates(Times.Once());
    }

    /// <summary>A player who gives up while the optional download ends does not reach the engine.</summary>
    [SuppressMessage("Usage", "VSTHRD003", Justification = "The test started this task.")]
    [Test]
    public async Task ACancelledRequestDoesNotWaitForTheOptionalDownloadAsync()
    {
        await this.RestAsync(LauncherPhase.Ready).ConfigureAwait(false);
        var downloads = new Downloads(this._updater);
        using var workflow = this.Create();
        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
        await downloads.StartedAsync(1).ConfigureAwait(false);
        using var player = new CancellationTokenSource();

        var repair = workflow.RepairAsync(player.Token);
        await player.CancelAsync().ConfigureAwait(false);

        Assert.That(async () => await repair.ConfigureAwait(false), Throws.InstanceOf<OperationCanceledException>());
        this._inner.Verify(inner => inner.RepairAsync(It.IsAny<CancellationToken>()), Times.Never);
        downloads.LetGo();
    }

    /// <summary>A downloaded update stays through the requests of the player and restarts at the next rest.</summary>
    /// <param name="phase">The phase of the running request.</param>
    [SuppressMessage("Usage", "VSTHRD003", Justification = "The test ends this task.")]
    [TestCase("Playing")]
    [TestCase("Downloading")]
    [TestCase("Applying")]
    [TestCase("VerifyingFiles")]
    public async Task TheRestartWaitsForTheRunningRequestAsync(string phase)
    {
        await this.RestAsync(LauncherPhase.Ready).ConfigureAwait(false);
        var (downloaded, claimed) = this.HoldQuietUpdate();
        var running = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        this._inner.Setup(inner => inner.ExecutePrimaryActionAsync(It.IsAny<CancellationToken>())).Returns(() =>
        {
            this.Show(Snapshot(Enum.Parse<LauncherPhase>(phase), PrimaryAction.None));
            return running.Task;
        });
        using var workflow = this.Create();
        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);

        // The download ends outside of a rest, so the update waits.
        this.Show(Snapshot(LauncherPhase.BlockedByProcess, PrimaryAction.Review));
        downloaded.SetResult();
        await Task.Delay(100).ConfigureAwait(false);

        var request = workflow.ExecutePrimaryActionAsync(CancellationToken.None);
        await Task.Delay(100).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            this._inner.Verify(inner => inner.ExecutePrimaryActionAsync(It.IsAny<CancellationToken>()), Times.Once);
            Assert.That(workflow.OptionalUpdate.IsCompleted, Is.False);
            Assert.That(claimed.Task.IsCompleted, Is.False);
            Assert.That(workflow.Current.Phase.ToString(), Is.EqualTo(phase));
        });

        this.Show(Snapshot(LauncherPhase.Ready, PrimaryAction.Play));
        running.SetResult();
        await request.ConfigureAwait(false);
        await claimed.Task.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);

        Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.Applying));
        this.VerifyQuietUpdates(Times.Once());
    }

    /// <summary>A paused download is not a rest, even when no request runs.</summary>
    [Test]
    public async Task APausedDownloadHoldsTheRestartBackAsync()
    {
        await this.RestAsync(LauncherPhase.Ready).ConfigureAwait(false);
        var (downloaded, claimed) = this.HoldQuietUpdate();
        using var workflow = this.Create();
        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
        this.Show(Snapshot(LauncherPhase.Paused, PrimaryAction.Resume));

        downloaded.SetResult();
        await Task.Delay(200).ConfigureAwait(false);
        Assert.That(claimed.Task.IsCompleted, Is.False);

        this.Show(Snapshot(LauncherPhase.Ready, PrimaryAction.Play));
        await workflow.ExecutePrimaryActionAsync(CancellationToken.None).ConfigureAwait(false);
        await claimed.Task.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
    }

    /// <summary>Outside of a rest, and without a manifest, nothing starts.</summary>
    /// <param name="phase">The phase after the start.</param>
    /// <param name="withManifest">Whether the engine got a manifest.</param>
    [TestCase("LauncherOutdated", true)]
    [TestCase("Paused", true)]
    [TestCase("BlockedByProcess", true)]
    [TestCase("BlockedByExtraFiles", true)]
    [TestCase("Error", false)]
    public async Task NoOptionalUpdateStartsOutsideOfARestAsync(string phase, bool withManifest)
    {
        if (withManifest)
        {
            await this._manifests.GetLatestAsync(CancellationToken.None).ConfigureAwait(false);
        }

        this.Show(Snapshot(Enum.Parse<LauncherPhase>(phase), PrimaryAction.None));
        using var workflow = this.Create();

        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
        await workflow.OptionalUpdate.ConfigureAwait(false);

        this.VerifyQuietUpdates(Times.Never());
    }

    /// <summary>An answer of the feed is not asked again; a postponed update is.</summary>
    /// <param name="status">How the first attempt ended.</param>
    /// <param name="attempts">The attempts after two rests.</param>
    [TestCase("UpToDate", 1)]
    [TestCase("Rejected", 1)]
    [TestCase("Failed", 1)]
    [TestCase("NotInstalled", 1)]
    [TestCase("Postponed", 2)]
    public async Task OnlyAPostponedUpdateIsTriedAgainAsync(string status, int attempts)
    {
        await this.RestAsync(LauncherPhase.Ready).ConfigureAwait(false);
        this.AnswerQuietly(Enum.Parse<LauncherUpdateStatus>(status));
        using var workflow = this.Create();

        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
        await workflow.OptionalUpdate.ConfigureAwait(false);
        await workflow.RepairAsync(CancellationToken.None).ConfigureAwait(false);
        await workflow.OptionalUpdate.ConfigureAwait(false);

        this.VerifyQuietUpdates(Times.Exactly(attempts));
        Assert.That(workflow.Current, Is.SameAs(this._inner.Object.Current));
        this._notifier.Verify(notifier => notifier.Notify(It.IsAny<string>()), Times.Never);
    }

    /// <summary>A restart which fails after the claim gives the window back, silently.</summary>
    [Test]
    public async Task AFailedOptionalRestartGivesTheWindowBackAsync()
    {
        await this.RestAsync(LauncherPhase.Ready).ConfigureAwait(false);
        this._updater
            .Setup(updater => updater.UpdateQuietlyAsync(
                It.IsAny<VerifiedManifest>(), It.IsAny<Func<CancellationToken, Task<VerifiedManifest?>>>(), It.IsAny<CancellationToken>()))
            .Returns(async (VerifiedManifest _, Func<CancellationToken, Task<VerifiedManifest?>> claim, CancellationToken token) =>
            {
                await claim(token).ConfigureAwait(false);
                return LauncherUpdateStatus.Failed;
            });
        using var workflow = this.Create();
        var shown = new List<LauncherSnapshot>();
        workflow.SnapshotChanged += (_, snapshot) => shown.Add(snapshot);

        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
        await workflow.OptionalUpdate.ConfigureAwait(false);
        await workflow.ExecutePrimaryActionAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(shown.Select(snapshot => snapshot.Phase), Is.EqualTo(new[] { LauncherPhase.Applying, LauncherPhase.Ready }));
            this._inner.Verify(inner => inner.ExecutePrimaryActionAsync(It.IsAny<CancellationToken>()), Times.Once);
            this._notifier.Verify(notifier => notifier.Notify(It.IsAny<string>()), Times.Never);
        });
    }

    /// <summary>The required update ends an optional download which still runs, and waits for it.</summary>
    [Test]
    public async Task TheRequiredUpdateEndsTheOptionalOneAsync()
    {
        await this.RestAsync(LauncherPhase.Ready).ConfigureAwait(false);
        var (_, claimed) = this.HoldQuietUpdate();
        using var workflow = this.Create();
        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
        var optional = workflow.OptionalUpdate;
        var endedBefore = false;
        this._updater.Setup(updater => updater.UpdateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() =>
        {
            endedBefore = optional.IsCompleted;
            return LauncherUpdateStatus.Restarting;
        });
        this.Show(Snapshot(LauncherPhase.LauncherOutdated, PrimaryAction.UpdateLauncher));

        await workflow.ExecutePrimaryActionAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(endedBefore, Is.True);
            Assert.That(claimed.Task.IsCompleted, Is.False);
            Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.Applying));
        });
    }

    /// <summary>Closing the application ends an optional update.</summary>
    [Test]
    public async Task ClosingEndsTheOptionalUpdateAsync()
    {
        await this.RestAsync(LauncherPhase.Ready).ConfigureAwait(false);
        var (_, claimed) = this.HoldQuietUpdate();
        var workflow = this.Create();
        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);

        workflow.Dispose();
        await workflow.OptionalUpdate.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);

        Assert.That(claimed.Task.IsCompleted, Is.False);
    }

    private static LauncherSnapshot Snapshot(LauncherPhase phase, PrimaryAction action) => new(
        phase, action, true, null, null, ServerStatus(), null, "1.0.0", null, 0, [], [], null);

    private static ServerStatus ServerStatus() => new(ServerAvailability.Unknown, null);

    private void Show(LauncherSnapshot snapshot) => this._inner.Setup(inner => inner.Current).Returns(snapshot);

    private void Answer(LauncherUpdateStatus status)
        => this._updater.Setup(updater => updater.UpdateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(status);

    private SelfUpdatingWorkflow Create()
        => new(this._inner.Object, this._updater.Object, this._notifier.Object, this._manifests);

    // The engine verified a manifest and shows the given phase.
    private async Task RestAsync(LauncherPhase phase)
    {
        await this._manifests.GetLatestAsync(CancellationToken.None).ConfigureAwait(false);
        this.Show(Snapshot(phase, PrimaryAction.Play));
    }

    // An updater which downloads until the test ends the download, then asks to restart.
    private (TaskCompletionSource Downloaded, TaskCompletionSource Claimed) HoldQuietUpdate()
    {
        var downloaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var claimed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        this._updater
            .Setup(updater => updater.UpdateQuietlyAsync(
                It.IsAny<VerifiedManifest>(), It.IsAny<Func<CancellationToken, Task<VerifiedManifest?>>>(), It.IsAny<CancellationToken>()))
            .Returns(async (VerifiedManifest _, Func<CancellationToken, Task<VerifiedManifest?>> claim, CancellationToken token) =>
            {
                await downloaded.Task.WaitAsync(token).ConfigureAwait(false);
                await claim(token).ConfigureAwait(false);
                claimed.SetResult();
                return LauncherUpdateStatus.Restarting;
            });
        return (downloaded, claimed);
    }

    private void AnswerQuietly(LauncherUpdateStatus status)
        => this._updater
            .Setup(updater => updater.UpdateQuietlyAsync(
                It.IsAny<VerifiedManifest>(), It.IsAny<Func<CancellationToken, Task<VerifiedManifest?>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(status);

    private void VerifyQuietUpdates(Times times)
        => this._updater.Verify(
            updater => updater.UpdateQuietlyAsync(
                It.IsAny<VerifiedManifest>(), It.IsAny<Func<CancellationToken, Task<VerifiedManifest?>>>(), It.IsAny<CancellationToken>()),
            times);

    // Optional downloads which end only when the test lets them, also after they were cancelled.
    private sealed class Downloads
    {
        private readonly Lock _lock = new();
        private TaskCompletionSource _letGo = Source();
        private TaskCompletionSource _cancelled = Source();
        private int _started;
        private int _running;

        public Downloads(Mock<ILauncherSelfUpdater> updater)
            => updater
                .Setup(self => self.UpdateQuietlyAsync(
                    It.IsAny<VerifiedManifest>(), It.IsAny<Func<CancellationToken, Task<VerifiedManifest?>>>(), It.IsAny<CancellationToken>()))
                .Returns((VerifiedManifest _, Func<CancellationToken, Task<VerifiedManifest?>> _, CancellationToken token) => this.RunAsync(token));

        public int Running => Volatile.Read(ref this._running);

        public Task StartedAsync(int count)
        {
            Assert.That(() => Volatile.Read(ref this._started), Is.EqualTo(count).After(10_000, 10));
            return Task.CompletedTask;
        }

        public Task CancelledAsync() => this._cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10));

        public void LetGo()
        {
            lock (this._lock)
            {
                this._letGo.TrySetResult();
            }
        }

        private static TaskCompletionSource Source() => new(TaskCreationOptions.RunContinuationsAsynchronously);

        [SuppressMessage("Usage", "VSTHRD003", Justification = "The test ends this task.")]
        private async Task<LauncherUpdateStatus> RunAsync(CancellationToken token)
        {
            Task letGo;
            lock (this._lock)
            {
                if (this._letGo.Task.IsCompleted)
                {
                    this._letGo = Source();
                }

                letGo = this._letGo.Task;
                this._cancelled = Source();
            }

            var cancelled = this._cancelled;
            await using var registration = token.Register(() => cancelled.TrySetResult());
            Interlocked.Increment(ref this._running);
            Interlocked.Increment(ref this._started);
            try
            {
                await letGo.ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                return LauncherUpdateStatus.Postponed;
            }
            finally
            {
                Interlocked.Decrement(ref this._running);
            }
        }
    }
}
