// <copyright file="LauncherWorkflowTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Workflow;

using System.ComponentModel;
using Moq;
using MuDynasty.Launcher.Core.Apply;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Planning;
using MuDynasty.Launcher.Core.Scanning;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;

// The tests start an operation, act while it runs and then await it.
#pragma warning disable VSTHRD003

/// <summary>Every transition of the table of architecture §3.8, with doubles of the services.</summary>
[TestFixture]
public class LauncherWorkflowTests
{
    private static readonly ExtraFileFinding Library = new("dinput8.dll", ExtraFileAction.Block, ExtraFileReason.BlockedPattern);
    private static readonly ExtraFileFinding AddedData = new("Data/added.bmd", ExtraFileAction.Quarantine, ExtraFileReason.UnlistedData);
    private static readonly ExtraFileFinding Notes = new("notes.txt", ExtraFileAction.Warn, ExtraFileReason.Unknown);
    private static readonly ExtraFileFinding Marked = new("Data", ExtraFileAction.Block, ExtraFileReason.CaseSensitiveDirectory);
    private static readonly BlockedProcess Cheat = new(
        new RunningProcessInfo(9, "cheat.exe", null),
        new ProcessRule("cheat.exe", null));

    /// <summary>The first snapshot shows the start and offers nothing.</summary>
    [Test]
    public void BeginsInTheStartPhase()
    {
        using var harness = new WorkflowHarness();

        Assert.That(harness.Now.Phase, Is.EqualTo(LauncherPhase.Starting));
        Assert.That((harness.Now.Action, harness.Now.ActionEnabled), Is.EqualTo((PrimaryAction.None, false)));
        Assert.That(harness.Now.LauncherVersion, Is.EqualTo("0.1.0"));
    }

    /// <summary>A verified installation is ready, after recovering first; the manifest fills the client and server.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StartsReadyAsync()
    {
        using var harness = new WorkflowHarness();

        await harness.StartAsync().ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.Ready, PrimaryAction.Play);
        Assert.That(harness.Calls, Is.EqualTo(new[] { "recover", "manifest", "scan Quick" }));
        Assert.That(harness.Now.Client, Is.EqualTo(harness.Manifest.Manifest.Client));
        Assert.That(harness.Now.GameServer, Is.EqualTo(harness.Manifest.Manifest.Server));
        Assert.That(harness.Now.ClientVersion, Is.EqualTo("1.0.0"));
        Assert.That(harness.Now.RepairedFiles, Is.Zero);
        await WaitForServerAsync(harness).ConfigureAwait(false);
        Assert.That(harness.Now.Server, Is.EqualTo(new ServerStatus(ServerAvailability.Online, 7)));
    }

    /// <summary>Without an index and without files the game is not installed.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StartsNotInstalledAsync()
    {
        using var harness = new WorkflowHarness { Index = null };

        await harness.StartAsync().ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.NotInstalled, PrimaryAction.Install);
        Assert.That(harness.Now.InstallSizeBytes, Is.EqualTo(harness.Manifest.Manifest.Files.Sum(file => file.Object.PackedSize)));
        Assert.That(harness.Now.ClientVersion, Is.Null);
        Assert.That(harness.Calls, Has.None.StartsWith("scan"));
    }

    /// <summary>Files without an index are checked; what matches is recorded and ready.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AdoptsFilesWithoutAnIndexAsync()
    {
        using var harness = new WorkflowHarness { Index = null };
        harness.Folder.WriteGameFile("Main.exe", [1]);

        await harness.StartAsync().ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.Ready, PrimaryAction.Play);
        Assert.That(harness.Calls, Is.EqualTo(new[] { "recover", "manifest", "scan Full", "apply" }));
    }

    /// <summary>A file which differs offers the update.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StartsWithAnUpdateAsync()
    {
        using var harness = new WorkflowHarness();
        harness.Damaged["Main.exe"] = FileState.Modified;

        await harness.StartAsync().ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.UpdateAvailable, PrimaryAction.Update);
        Assert.That(harness.Calls, Has.No.Member("download"));
        Assert.That(
            harness.Now.Message,
            Is.EqualTo(new LauncherMessage(LauncherErrorCode.None, harness.Manifest.Manifest.Version, null)),
            "the window needs the published version");
    }

    /// <summary>A manifest which needs a newer launcher blocks, and names the version.</summary>
    /// <param name="required">The required version.</param>
    /// <param name="outdated">Whether the launcher 0.1.0 is too old.</param>
    /// <returns>The task.</returns>
    [TestCase("0.1.1", true)]
    [TestCase("1.0.0-beta", true)]
    [TestCase("0.1.0", false)]
    [TestCase("0.0.9", false)]
    public async Task ChecksTheLauncherVersionAsync(string required, bool outdated)
    {
        using var harness = new WorkflowHarness();
        harness.Manifest = new ManifestBuilder { MinLauncherVersion = required }.BuildVerified();

        await harness.StartAsync().ConfigureAwait(false);

        if (outdated)
        {
            AssertPhase(harness, LauncherPhase.LauncherOutdated, PrimaryAction.UpdateLauncher);
            Assert.That(harness.Now.Message!.Argument, Is.EqualTo(required));
            await harness.PressAsync().ConfigureAwait(false);
            Assert.That(harness.Calls.Count(call => call == "manifest"), Is.EqualTo(2));
        }
        else
        {
            Assert.That(harness.Now.Phase, Is.Not.EqualTo(LauncherPhase.LauncherOutdated));
        }
    }

    /// <summary>A stable launcher without root keys recovers, then stops without asking any source.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task WithoutRootKeysNothingIsAskedAsync()
    {
        using var harness = new WorkflowHarness { Roots = new TrustedKeyRing([]) };

        await harness.StartAsync().ConfigureAwait(false);

        AssertError(harness, LauncherErrorCode.NoTrustedKeys);
        Assert.That(harness.Calls, Is.EqualTo(new[] { "recover" }));
    }

    /// <summary>A recovered apply asks for a complete check.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ARecoveryAsksForAFullCheckAsync()
    {
        using var harness = new WorkflowHarness();
        harness.Applier.Setup(mock => mock.RecoverAsync(It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromResult(JournalRecovery.RolledBack));

        await harness.StartAsync().ConfigureAwait(false);

        Assert.That(harness.Calls, Has.Member("scan Full"));
        Assert.That(harness.State.FullCheckRequested, Is.False, "the full check which passed answers the request");
        Assert.That(harness.State.LastFullCheck, Is.EqualTo(TestClock.Now));
    }

    /// <summary>A complete check is due by request, by age, or for another version.</summary>
    /// <param name="reason">Why.</param>
    /// <param name="mode">The expected scan.</param>
    /// <returns>The task.</returns>
    [TestCase("none", "Quick")]
    [TestCase("requested", "Full")]
    [TestCase("never", "Full")]
    [TestCase("old", "Full")]
    [TestCase("version", "Full")]
    public async Task ChoosesTheScanModeAsync(string reason, string mode)
    {
        using var harness = new WorkflowHarness();
        harness.State = reason switch
        {
            "requested" => harness.State with { FullCheckRequested = true },
            "never" => harness.State with { LastFullCheck = null },
            "old" => harness.State with { LastFullCheck = TestClock.Now.AddDays(-7) },
            _ => harness.State,
        };
        if (reason == "version")
        {
            harness.Index = harness.Index! with { Version = "0.9.0" };
        }

        await harness.StartAsync().ConfigureAwait(false);

        Assert.That(harness.Calls, Has.Member("scan " + mode));
    }

    /// <summary>A failure of the sources or the recovery shows its code and offers to retry.</summary>
    /// <param name="failure">The failure.</param>
    /// <param name="code">The expected code.</param>
    /// <returns>The task.</returns>
    [TestCase("network", LauncherErrorCode.ManifestUnavailable)]
    [TestCase("rejected", LauncherErrorCode.ManifestRejected)]
    [TestCase("clock", LauncherErrorCode.ClockSkew)]
    [TestCase("keys-clock", LauncherErrorCode.ClockSkew)]
    [TestCase("unsafe", LauncherErrorCode.UnsafeInstallPath)]
    [TestCase("running", LauncherErrorCode.GameRunning)]
    [TestCase("journal", LauncherErrorCode.ApplyFailed)]
    [TestCase("other", LauncherErrorCode.Unexpected)]
    public async Task ShowsFailuresOfTheStartAsync(string failure, LauncherErrorCode code)
    {
        using var harness = new WorkflowHarness();
        var source = new Uri("https://cdn.example.invalid/manifests/stable.json");
        Exception Unavailable(ManifestFetchFailure kind, Exception error) => new ManifestUnavailableException([(source, kind, error)]);
        Exception exception = failure switch
        {
            "network" => Unavailable(ManifestFetchFailure.Network, new HttpRequestException()),
            "rejected" => Unavailable(ManifestFetchFailure.Rejected, new ManifestRejectedException(ManifestRejectionReason.Expired, "old")),
            "clock" => Unavailable(ManifestFetchFailure.Rejected, new ManifestRejectedException(ManifestRejectionReason.NotYetValid, "early")),
            "keys-clock" => Unavailable(ManifestFetchFailure.Rejected, new KeysRejectedException(KeysRejectionReason.NotYetValid, "early")),
            "unsafe" => new UnsafePathException("game", "is a link"),
            "running" => new GameRunningException(3),
            "journal" => new IOException("the journal cannot be read"),
            _ => new InvalidOperationException("surprise"),
        };
        if (failure is "unsafe" or "running" or "journal")
        {
            harness.Applier.Setup(mock => mock.RecoverAsync(It.IsAny<CancellationToken>())).Throws(exception);
        }
        else
        {
            harness.Provider.Setup(mock => mock.GetLatestAsync(It.IsAny<CancellationToken>())).Throws(exception);
        }

        await harness.StartAsync().ConfigureAwait(false);

        AssertError(harness, code);
        Assert.That(harness.Now.Message!.LogDetail, Does.StartWith(exception.GetType().Name));
        if (failure == "unsafe")
        {
            Assert.That(harness.Now.Message.Argument, Is.EqualTo("game"));
        }
    }

    /// <summary>The detail of a failure names no folder of the player.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TheDetailHidesTheFoldersOfThePlayerAsync()
    {
        using var harness = new WorkflowHarness();
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        harness.Provider.Setup(mock => mock.GetLatestAsync(It.IsAny<CancellationToken>()))
            .Throws(new IOException($"no access to {local}\\x and {profile}\\y"));

        await harness.StartAsync().ConfigureAwait(false);

        Assert.That(harness.Now.Message!.LogDetail, Does.Contain(@"%LOCALAPPDATA%\x").And.Contain(@"%USERPROFILE%\y"));
        Assert.That(harness.Now.Message.LogDetail, Does.Not.Contain(profile));
    }

    /// <summary>Retrying after a failure runs the start again.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RetryStartsAgainAsync()
    {
        using var harness = new WorkflowHarness();
        harness.Provider.SetupSequence(mock => mock.GetLatestAsync(It.IsAny<CancellationToken>()))
            .Throws(new ManifestUnavailableException([]))
            .Returns(new ValueTask<VerifiedManifest>(harness.Manifest));
        await harness.StartAsync().ConfigureAwait(false);

        await harness.PressAsync().ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.Ready, PrimaryAction.Play);
        Assert.That(harness.Now.Message, Is.Null);
    }

    /// <summary>Installing downloads, applies, verifies and ends ready, without reporting repairs.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task InstallsAsync()
    {
        using var harness = new WorkflowHarness { Index = null };
        foreach (var file in harness.Manifest.Manifest.Files)
        {
            harness.Damaged[file.Path.Value] = FileState.Missing;
        }

        var phases = new List<LauncherPhase>();
        harness.Download = _ =>
        {
            phases.Add(harness.Now.Phase);
            Assert.That(harness.Now.Action, Is.EqualTo(PrimaryAction.Pause));
            Assert.That(harness.Now.Transfer!.BytesTotal, Is.EqualTo(10));
            Assert.That(harness.Now.ClientVersion, Is.EqualTo("1.0.0"));
            return Task.CompletedTask;
        };
        await harness.StartAsync().ConfigureAwait(false);
        harness.Calls.Clear();

        await harness.PressAsync().ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.Ready, PrimaryAction.Play);
        Assert.That(harness.Calls, Is.EqualTo(new[] { "scan Full", "download", "apply", "scan Quick" }));
        Assert.That(phases, Is.EqualTo(new[] { LauncherPhase.Downloading }));
        Assert.That(harness.Now.Transfer, Is.Null);
        Assert.That(harness.Now.RepairedFiles, Is.Zero);
    }

    /// <summary>The progress of the apply is shown while it runs, and is gone afterwards.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ShowsTheProgressOfTheApplyAsync()
    {
        using var harness = new WorkflowHarness();
        harness.Damaged["Main.exe"] = FileState.Modified;
        await harness.StartAsync().ConfigureAwait(false);
        var shown = new List<ApplyProgress?>();
        harness.Applier.Setup(mock => mock.ApplyAsync(It.IsAny<UpdatePlan>(), It.IsAny<StagedSet>(), It.IsAny<IProgress<ApplyProgress>?>(), It.IsAny<CancellationToken>()))
            .Returns((UpdatePlan plan, StagedSet _, IProgress<ApplyProgress>? progress, CancellationToken _) =>
            {
                shown.Add(harness.Now.Apply);
                progress!.Report(new ApplyProgress(ApplyActivity.Verifying, 1, 1));
                shown.Add(harness.Now.Apply);
                progress.Report(new ApplyProgress(ApplyActivity.Installing, 0, 1));
                shown.Add(harness.Now.Apply);
                Assert.That(harness.Now.Phase, Is.EqualTo(LauncherPhase.Applying));
                harness.Damaged.Clear();
                harness.Index = WorkflowHarness.IndexOf(plan.Target);
                return ValueTask.CompletedTask;
            });

        await harness.PressAsync().ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.Ready, PrimaryAction.Play);
        Assert.That(
            shown,
            Is.EqualTo(new[] { null, new ApplyProgress(ApplyActivity.Verifying, 1, 1), new ApplyProgress(ApplyActivity.Installing, 0, 1) }));
        Assert.That(harness.Now.Apply, Is.Null);
    }

    /// <summary>A verification which still finds differences offers the update again.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AFailedVerificationOffersTheUpdateAsync()
    {
        using var harness = new WorkflowHarness();
        harness.Damaged["Main.exe"] = FileState.Modified;
        await harness.StartAsync().ConfigureAwait(false);
        harness.Applier.Setup(mock => mock.ApplyAsync(It.IsAny<UpdatePlan>(), It.IsAny<StagedSet>(), It.IsAny<IProgress<ApplyProgress>?>(), It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.CompletedTask);

        await harness.PressAsync().ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.UpdateAvailable, PrimaryAction.Update);
    }

    /// <summary>Pause cancels the download, resume downloads the same plan again.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task PausesAndResumesAsync()
    {
        using var harness = new WorkflowHarness();
        harness.Damaged["Main.exe"] = FileState.Modified;
        harness.Download = token => Task.Delay(Timeout.Infinite, token);
        await harness.StartAsync().ConfigureAwait(false);
        var installing = harness.PressAsync();
        await harness.WaitForAsync(LauncherPhase.Downloading).ConfigureAwait(false);

        await harness.PressAsync().ConfigureAwait(false);
        await installing.ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.Paused, PrimaryAction.Resume);
        Assert.That(harness.Now.Transfer!.BytesDone, Is.EqualTo(1));
        Assert.That(harness.Calls, Has.No.Member("apply"));

        harness.Download = null;
        harness.Calls.Clear();
        await harness.PressAsync().ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.Ready, PrimaryAction.Play);
        Assert.That(harness.Calls, Is.EqualTo(new[] { "download", "apply", "scan Quick" }));
        Assert.That(harness.Now.RepairedFiles, Is.EqualTo(1));
    }

    /// <summary>A second click right after the download began does not pause it.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ADoubleClickDoesNotPauseAsync()
    {
        using var harness = new WorkflowHarness { PauseGuard = TimeSpan.FromHours(1) };
        harness.Damaged["Main.exe"] = FileState.Modified;
        var release = new TaskCompletionSource();
        harness.Download = token => release.Task.WaitAsync(token);
        await harness.StartAsync().ConfigureAwait(false);
        var installing = harness.PressAsync();
        await harness.WaitForAsync(LauncherPhase.Downloading).ConfigureAwait(false);

        await harness.PressAsync().ConfigureAwait(false);
        release.SetResult();
        await installing.ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.Ready, PrimaryAction.Play);
    }

    /// <summary>A repair is ignored while a download runs.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RepairIsIgnoredDuringADownloadAsync()
    {
        using var harness = new WorkflowHarness();
        harness.Damaged["Main.exe"] = FileState.Modified;
        var release = new TaskCompletionSource();
        harness.Download = _ => release.Task;
        await harness.StartAsync().ConfigureAwait(false);
        var installing = harness.PressAsync();
        await harness.WaitForAsync(LauncherPhase.Downloading).ConfigureAwait(false);

        await harness.Workflow.RepairAsync(CancellationToken.None).ConfigureAwait(false);
        release.SetResult();
        await installing.ConfigureAwait(false);

        Assert.That(harness.Calls.Count(call => call == "manifest"), Is.EqualTo(1));
    }

    /// <summary>Failures of the download show their code.</summary>
    /// <param name="failure">The failure.</param>
    /// <param name="code">The expected code.</param>
    /// <returns>The task.</returns>
    [TestCase("mirrors", LauncherErrorCode.DownloadFailed)]
    [TestCase("disk", LauncherErrorCode.InsufficientDiskSpace)]
    [TestCase("io", LauncherErrorCode.DownloadFailed)]
    [TestCase("unsafe", LauncherErrorCode.UnsafeInstallPath)]
    [TestCase("timeout", LauncherErrorCode.DownloadFailed)]
    public async Task ShowsFailuresOfTheDownloadAsync(string failure, LauncherErrorCode code)
    {
        using var harness = new WorkflowHarness();
        harness.Damaged["Main.exe"] = FileState.Modified;
        Exception exception = failure switch
        {
            "mirrors" => new ObjectUnavailableException(harness.Manifest.Manifest.Files[0]),
            "disk" => new InsufficientDiskSpaceException(10, 1),
            "io" => new IOException("broken"),
            "unsafe" => new UnsafePathException("cache", "is a link"),
            _ => new OperationCanceledException("not asked for"),
        };
        harness.Download = _ => Task.FromException(exception);
        await harness.StartAsync().ConfigureAwait(false);

        await harness.PressAsync().ConfigureAwait(false);

        AssertError(harness, code);
    }

    /// <summary>A failed apply recovers, asks for a full check, scans again and reports the failure.</summary>
    /// <param name="failure">The failure.</param>
    /// <param name="code">The expected code.</param>
    /// <returns>The task.</returns>
    [TestCase("io", LauncherErrorCode.ApplyFailed)]
    [TestCase("data", LauncherErrorCode.ApplyFailed)]
    [TestCase("unsafe", LauncherErrorCode.UnsafeInstallPath)]
    [TestCase("disk", LauncherErrorCode.InsufficientDiskSpace)]
    public async Task RecoversAfterAFailedApplyAsync(string failure, LauncherErrorCode code)
    {
        using var harness = new WorkflowHarness();
        harness.Damaged["Main.exe"] = FileState.Modified;
        await harness.StartAsync().ConfigureAwait(false);
        harness.Calls.Clear();
        Exception exception = failure switch
        {
            "io" => new IOException("broken"),
            "data" => new InvalidDataException("wrong"),
            "unsafe" => new UnsafePathException("game", "is a link"),
            _ => new InsufficientDiskSpaceException(10, 1),
        };
        harness.Applier.Setup(mock => mock.ApplyAsync(It.IsAny<UpdatePlan>(), It.IsAny<StagedSet>(), It.IsAny<IProgress<ApplyProgress>?>(), It.IsAny<CancellationToken>()))
            .Throws(exception);

        await harness.PressAsync().ConfigureAwait(false);

        AssertError(harness, code);
        Assert.That(harness.Calls, Is.EqualTo(new[] { "scan Quick", "download", "recover", "scan Full" }));
        Assert.That(harness.State.FullCheckRequested, Is.True);
    }

    /// <summary>A refused plan is a mistake of the flow: it recovers and tries once more, silently.</summary>
    /// <param name="failures">How often the applier refuses.</param>
    /// <param name="phase">The expected end.</param>
    /// <returns>The task.</returns>
    [TestCase(1, LauncherPhase.Ready)]
    [TestCase(2, LauncherPhase.Error)]
    public async Task PlansAgainOnceAfterARefusedPlanAsync(int failures, LauncherPhase phase)
    {
        using var harness = new WorkflowHarness();
        harness.Damaged["Main.exe"] = FileState.Modified;
        await harness.StartAsync().ConfigureAwait(false);
        var left = failures;
        harness.Applier.Setup(mock => mock.ApplyAsync(It.IsAny<UpdatePlan>(), It.IsAny<StagedSet>(), It.IsAny<IProgress<ApplyProgress>?>(), It.IsAny<CancellationToken>()))
            .Returns((UpdatePlan plan, StagedSet _, IProgress<ApplyProgress>? _, CancellationToken _) =>
            {
                if (left-- > 0)
                {
                    throw new InvalidOperationException("a journal is left over");
                }

                harness.Damaged.Clear();
                harness.Index = WorkflowHarness.IndexOf(plan.Target);
                return ValueTask.CompletedTask;
            });

        await harness.PressAsync().ConfigureAwait(false);

        Assert.That(harness.Now.Phase, Is.EqualTo(phase));
        Assert.That(harness.Calls.Count(call => call == "download"), Is.EqualTo(2));
    }

    /// <summary>A failed apply is reported even when the recovery fails too.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ReportsTheApplyWhenTheRecoveryFailsTooAsync()
    {
        using var harness = new WorkflowHarness();
        harness.Damaged["Main.exe"] = FileState.Modified;
        await harness.StartAsync().ConfigureAwait(false);
        harness.Applier.Setup(mock => mock.ApplyAsync(It.IsAny<UpdatePlan>(), It.IsAny<StagedSet>(), It.IsAny<IProgress<ApplyProgress>?>(), It.IsAny<CancellationToken>()))
            .Throws(new InvalidOperationException("first"));
        harness.Applier.Setup(mock => mock.RecoverAsync(It.IsAny<CancellationToken>())).Throws(new IOException("second"));

        await harness.PressAsync().ConfigureAwait(false);

        AssertError(harness, LauncherErrorCode.ApplyFailed);
        Assert.That(harness.Now.Message!.LogDetail, Does.Contain("first"));
    }

    /// <summary>A running game stops the apply without a recovery.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ARunningGameStopsTheApplyAsync()
    {
        using var harness = new WorkflowHarness();
        harness.Damaged["Main.exe"] = FileState.Modified;
        await harness.StartAsync().ConfigureAwait(false);
        harness.Calls.Clear();
        harness.Applier.Setup(mock => mock.ApplyAsync(It.IsAny<UpdatePlan>(), It.IsAny<StagedSet>(), It.IsAny<IProgress<ApplyProgress>?>(), It.IsAny<CancellationToken>()))
            .Throws(new GameRunningException(5));

        await harness.PressAsync().ConfigureAwait(false);

        AssertError(harness, LauncherErrorCode.GameRunning);
        Assert.That(harness.Calls, Has.No.Member("recover"));
    }

    /// <summary>Playing checks, writes the configuration, starts the game and returns to ready.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task PlaysAsync()
    {
        using var harness = new WorkflowHarness();
        harness.GameExit = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        await harness.StartAsync().ConfigureAwait(false);
        harness.Calls.Clear();

        var playing = harness.PressAsync();
        await harness.WaitForAsync(LauncherPhase.Playing).ConfigureAwait(false);
        Assert.That((harness.Now.Action, harness.Now.ActionEnabled), Is.EqualTo((PrimaryAction.None, false)));
        await harness.PressAsync().ConfigureAwait(false);
        await harness.Workflow.RepairAsync(CancellationToken.None).ConfigureAwait(false);
        harness.GameExit.SetResult(0);
        await playing.ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.Ready, PrimaryAction.Play);
        Assert.That(harness.Calls, Is.EqualTo(new[] { "inspect", "processes", "scan Quick", "config", "launch" }));
        Assert.That(harness.State.FullCheckRequested, Is.False);
        harness.Config.Verify(mock => mock.WriteAsync(
            harness.Manifest.Manifest.Client,
            harness.Settings,
            harness.Manifest.Manifest.Server,
            It.IsAny<CancellationToken>()));
    }

    /// <summary>Two clicks on "Play" at once start one game.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TwoClicksStartOneGameAsync()
    {
        using var harness = new WorkflowHarness();
        await harness.StartAsync().ConfigureAwait(false);

        await Task.WhenAll(harness.PressAsync(), harness.PressAsync(), harness.PressAsync()).ConfigureAwait(false);

        Assert.That(harness.Calls.Count(call => call == "launch"), Is.EqualTo(1));
    }

    /// <summary>A damaged file is repaired before the game starts, and counted.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task PlayingRepairsFirstAsync()
    {
        using var harness = new WorkflowHarness();
        await harness.StartAsync().ConfigureAwait(false);
        harness.Damaged["Data/Local/Item.bmd"] = FileState.Modified;
        harness.Calls.Clear();

        await harness.PressAsync().ConfigureAwait(false);

        Assert.That(
            harness.Calls,
            Is.EqualTo(new[] { "inspect", "processes", "scan Quick", "download", "apply", "scan Quick", "config", "launch" }));
        AssertPhase(harness, LauncherPhase.Ready, PrimaryAction.Play);
        Assert.That(harness.Now.RepairedFiles, Is.EqualTo(1));
    }

    /// <summary>An early error of the game asks for a full check; a late one or a normal end does not.</summary>
    /// <param name="exitCode">The code.</param>
    /// <param name="seconds">How long the game ran.</param>
    /// <param name="requested">Whether a full check is requested.</param>
    /// <returns>The task.</returns>
    [TestCase(1, 5, true)]
    [TestCase(-1073741819, 29, true)]
    [TestCase(1, 30, false)]
    [TestCase(0, 1, false)]
    public async Task AnEarlyCrashAsksForAFullCheckAsync(int exitCode, int seconds, bool requested)
    {
        using var harness = new WorkflowHarness();
        harness.GameExit = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        await harness.StartAsync().ConfigureAwait(false);
        var playing = harness.PressAsync();
        await harness.WaitForAsync(LauncherPhase.Playing).ConfigureAwait(false);

        harness.Time.Advance(TimeSpan.FromSeconds(seconds));
        harness.GameExit.SetResult(exitCode);
        await playing.ConfigureAwait(false);

        Assert.That(harness.State.FullCheckRequested, Is.EqualTo(requested));
        Assert.That(harness.Now.Phase, Is.EqualTo(LauncherPhase.Ready));
    }

    /// <summary>Failures of the start of the game show their code.</summary>
    /// <param name="failure">The failure.</param>
    /// <param name="code">The expected code.</param>
    /// <returns>The task.</returns>
    [TestCase("mismatch", LauncherErrorCode.ExecutableMismatch)]
    [TestCase("windows", LauncherErrorCode.LaunchFailed)]
    [TestCase("config", LauncherErrorCode.LaunchFailed)]
    [TestCase("unsafe", LauncherErrorCode.UnsafeInstallPath)]
    public async Task ShowsFailuresOfTheLaunchAsync(string failure, LauncherErrorCode code)
    {
        using var harness = new WorkflowHarness();
        await harness.StartAsync().ConfigureAwait(false);
        Exception exception = failure switch
        {
            "mismatch" => new ExecutableMismatchException(ManifestPath.Create("Main.exe")),
            "windows" => new Win32Exception(5),
            "config" => new UnauthorizedAccessException(),
            _ => new UnsafePathException("game/Main.exe", "is a link"),
        };
        if (failure == "config")
        {
            harness.Config
                .Setup(mock => mock.WriteAsync(It.IsAny<ClientInfo>(), It.IsAny<GameSettings>(), It.IsAny<ServerEndpoint>(), It.IsAny<CancellationToken>()))
                .Throws(exception);
        }
        else
        {
            harness.Game
                .Setup(mock => mock.LaunchAsync(It.IsAny<VerifiedManifest>(), It.IsAny<InstallLayout>(), It.IsAny<CancellationToken>()))
                .Throws(exception);
        }

        await harness.PressAsync().ConfigureAwait(false);

        AssertError(harness, code);
        Assert.That(harness.State.FullCheckRequested, Is.EqualTo(failure == "mismatch"));
    }

    /// <summary>A blocking extra file stops the game; the review shows it with the warnings.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ABlockingFileStopsTheGameAsync()
    {
        using var harness = new WorkflowHarness();
        await harness.StartAsync().ConfigureAwait(false);
        harness.Extras.AddRange([Library, AddedData, Notes]);
        harness.Calls.Clear();

        await harness.PressAsync().ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.BlockedByExtraFiles, PrimaryAction.Review);
        Assert.That(harness.Now.ExtraFiles, Is.EqualTo(new[] { Library, Notes }));
        Assert.That(harness.Calls, Is.EqualTo(new[] { "inspect", "isolate Data/added.bmd" }));
    }

    /// <summary>A blocking file which the start of the game finds shows the same phase as one found before.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ABlockingFileFoundAtTheStartStopsTheGameAsync()
    {
        using var harness = new WorkflowHarness();
        await harness.StartAsync().ConfigureAwait(false);
        harness.Game
            .Setup(mock => mock.LaunchAsync(It.IsAny<VerifiedManifest>(), It.IsAny<InstallLayout>(), It.IsAny<CancellationToken>()))
            .Throws(new ExtraFilesBlockedException([Library, AddedData, Notes]));

        await harness.PressAsync().ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.BlockedByExtraFiles, PrimaryAction.Review);
        Assert.That(harness.Now.ExtraFiles, Is.EqualTo(new[] { Library, Notes }));
        Assert.That(harness.State.FullCheckRequested, Is.False);
    }

    /// <summary>Added data is isolated by itself and warnings do not stop the game.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task PlaysWithWarningsAfterIsolatingAddedDataAsync()
    {
        using var harness = new WorkflowHarness();
        await harness.StartAsync().ConfigureAwait(false);
        harness.Extras.AddRange([AddedData, Notes]);

        await harness.PressAsync().ConfigureAwait(false);

        Assert.That(harness.Calls, Has.Member("isolate Data/added.bmd").And.Member("launch").And.No.Member("isolate notes.txt"));
        Assert.That(harness.Now.ExtraFiles, Is.EqualTo(new[] { Notes }));
    }

    /// <summary>A failing inspection or isolation never lets the player continue.</summary>
    /// <param name="inspection">Whether the inspection fails; else the isolation.</param>
    /// <returns>The task.</returns>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AFailedCheckDoesNotLetThePlayerContinueAsync(bool inspection)
    {
        using var harness = new WorkflowHarness();
        await harness.StartAsync().ConfigureAwait(false);
        harness.Extras.Add(AddedData);
        if (inspection)
        {
            harness.Inspector
                .Setup(mock => mock.InspectAsync(It.IsAny<InstallLayout>(), It.IsAny<VerifiedManifest>(), It.IsAny<CancellationToken>()))
                .Throws(new IOException("unreadable"));
        }
        else
        {
            harness.Quarantine
                .Setup(mock => mock.IsolateAsync(It.IsAny<InstallLayout>(), It.IsAny<ExtraFileFinding>(), It.IsAny<CancellationToken>()))
                .Throws(new IOException("locked"));
        }

        await harness.PressAsync().ConfigureAwait(false);

        AssertError(harness, LauncherErrorCode.Unexpected);
        Assert.That(harness.Calls, Has.No.Member("launch"));
    }

    /// <summary>A blocked program stops the game; the review checks again.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ABlockedProgramStopsTheGameAsync()
    {
        using var harness = new WorkflowHarness();
        await harness.StartAsync().ConfigureAwait(false);
        harness.Blocked.Add(Cheat);

        await harness.PressAsync().ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.BlockedByProcess, PrimaryAction.Review);
        Assert.That(harness.Now.BlockedProcesses, Is.EqualTo(new[] { Cheat }));
        Assert.That(harness.Calls, Has.No.Member("launch"));

        harness.Blocked.Clear();
        await harness.PressAsync().ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.Ready, PrimaryAction.Play);
        Assert.That(harness.Now.BlockedProcesses, Is.Empty);
    }

    /// <summary>Isolating moves the blocking files and checks again; a marked folder stays for the player.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task IsolatesBlockingFilesAsync()
    {
        using var harness = new WorkflowHarness();
        await harness.StartAsync().ConfigureAwait(false);
        harness.Extras.AddRange([Library, Marked, Notes]);
        await harness.PressAsync().ConfigureAwait(false);
        harness.Calls.Clear();

        await harness.Workflow.IsolateExtraFilesAsync(CancellationToken.None).ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.BlockedByExtraFiles, PrimaryAction.Review);
        Assert.That(harness.Now.ExtraFiles, Is.EqualTo(new[] { Marked, Notes }));
        Assert.That(harness.Calls.Where(call => call.StartsWith("isolate", StringComparison.Ordinal)), Is.EqualTo(new[] { "isolate dinput8.dll" }));

        harness.Extras.Remove(Marked);
        await harness.Workflow.IsolateExtraFilesAsync(CancellationToken.None).ConfigureAwait(false);
        AssertPhase(harness, LauncherPhase.Ready, PrimaryAction.Play);
    }

    /// <summary>Deleting takes only findings which are shown, isolates and removes them, then checks again.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DeletesOnlyShownFindingsAsync()
    {
        using var harness = new WorkflowHarness();
        await harness.StartAsync().ConfigureAwait(false);
        harness.Extras.AddRange([Library, Notes]);
        await harness.PressAsync().ConfigureAwait(false);
        harness.Calls.Clear();
        var foreign = new ExtraFileFinding("Main.exe", ExtraFileAction.Block, ExtraFileReason.BlockedPattern);

        await harness.Workflow.DeleteExtraFilesAsync([foreign], CancellationToken.None).ConfigureAwait(false);
        Assert.That(harness.Calls, Is.Empty);

        await harness.Workflow.DeleteExtraFilesAsync([foreign, Library], CancellationToken.None).ConfigureAwait(false);

        Assert.That(harness.Calls.Take(2), Is.EqualTo(new[] { "isolate dinput8.dll", "delete dinput8.dll" }));
        Assert.That(harness.Calls, Has.No.Member("isolate Main.exe"));
        AssertPhase(harness, LauncherPhase.Ready, PrimaryAction.Play);
        Assert.That(harness.Now.ExtraFiles, Is.EqualTo(new[] { Notes }));
    }

    /// <summary>A finding which is already gone does not fail the deletion.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AGoneFileIsNotAFailureAsync()
    {
        using var harness = new WorkflowHarness();
        await harness.StartAsync().ConfigureAwait(false);
        harness.Extras.Add(Library);
        await harness.PressAsync().ConfigureAwait(false);
        harness.Quarantine
            .Setup(mock => mock.IsolateAsync(It.IsAny<InstallLayout>(), Library, It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                harness.Extras.Clear();
                throw new FileNotFoundException();
            });

        await harness.Workflow.DeleteExtraFilesAsync([Library], CancellationToken.None).ConfigureAwait(false);

        AssertPhase(harness, LauncherPhase.Ready, PrimaryAction.Play);
    }

    /// <summary>Repair checks everything completely and fixes what differs.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RepairsWithAFullCheckAsync()
    {
        using var harness = new WorkflowHarness();
        await harness.StartAsync().ConfigureAwait(false);
        harness.Damaged["Main.exe"] = FileState.Modified;
        harness.Calls.Clear();

        await harness.Workflow.RepairAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.That(
            harness.Calls,
            Is.EqualTo(new[] { "recover", "manifest", "inspect", "processes", "scan Full", "download", "apply", "scan Quick" }));
        AssertPhase(harness, LauncherPhase.Ready, PrimaryAction.Play);
        Assert.That(harness.Now.RepairedFiles, Is.EqualTo(1));
    }

    /// <summary>Cancelling an operation from outside ends it with an exception and leaves a usable button.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task CancellingFromOutsideLeavesARetryAsync()
    {
        using var harness = new WorkflowHarness();
        harness.Damaged["Main.exe"] = FileState.Modified;
        harness.Download = token => Task.Delay(Timeout.Infinite, token);
        await harness.StartAsync().ConfigureAwait(false);
        using var cancel = new CancellationTokenSource();
        var installing = harness.Workflow.ExecutePrimaryActionAsync(cancel.Token);
        await harness.WaitForAsync(LauncherPhase.Downloading).ConfigureAwait(false);

        await cancel.CancelAsync().ConfigureAwait(false);

        Assert.That(async () => await installing.ConfigureAwait(false), Throws.InstanceOf<OperationCanceledException>());
        AssertError(harness, LauncherErrorCode.Unexpected);
    }

    /// <summary>The speed limit reaches the limiter; nothing and zero mean no limit.</summary>
    [Test]
    public void SetsTheSpeedLimit()
    {
        using var harness = new WorkflowHarness();

        harness.Workflow.SetBandwidthLimit(1000);
        harness.Limiter.VerifySet(mock => mock.MaxBytesPerSecond = 1000);
        harness.Workflow.SetBandwidthLimit(0);
        harness.Workflow.SetBandwidthLimit(null);
        harness.Limiter.VerifySet(mock => mock.MaxBytesPerSecond = null, Times.Exactly(2));
    }

    private static void AssertPhase(WorkflowHarness harness, LauncherPhase phase, PrimaryAction action)
    {
        Assert.That(harness.Now.Phase, Is.EqualTo(phase), harness.Now.Message?.LogDetail);
        Assert.That((harness.Now.Action, harness.Now.ActionEnabled), Is.EqualTo((action, true)));
    }

    private static void AssertError(WorkflowHarness harness, LauncherErrorCode code)
    {
        AssertPhase(harness, LauncherPhase.Error, PrimaryAction.Retry);
        Assert.That(harness.Now.Message!.Code, Is.EqualTo(code), harness.Now.Message.LogDetail);
    }

    private static async Task WaitForServerAsync(WorkflowHarness harness)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (harness.Now.Server.Availability == ServerAvailability.Unknown)
        {
            await Task.Delay(5, limit.Token).ConfigureAwait(false);
        }
    }
}
