// <copyright file="JournaledUpdateApplierTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Apply;

using Moq;
using MuDynasty.Launcher.Core.Apply;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Scanning;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.Core.Tests.Storage;
using MuDynasty.Launcher.Core.Tests.Transfer;
using MuDynasty.Launcher.Core.Transfer;

/// <summary>Checks that an apply survives a cut at any point.</summary>
[TestFixture]
public class JournaledUpdateApplierTests
{
    /// <summary>A complete apply installs B, deletes the old folders and cleans up.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task InstallsTheNewVersionAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);

        await scenario.Engine.Applier().ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false);

        await scenario.AssertInstalledAsync(UpdateScenario.VersionB, 21).ConfigureAwait(false);
        scenario.AssertClean();
        Assert.That(Directory.Exists(scenario.Engine.Install.GamePath("gone")), Is.False);
        Assert.That(Directory.EnumerateFiles(scenario.Engine.Layout.StagedDirectory), Is.Empty);
        Assert.That(await scenario.Engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false), Is.EqualTo(JournalRecovery.NothingToDo));
    }

    /// <summary>
    /// The power is cut before every single step, and again before every step of the recovery. The result is
    /// exactly A before the commit and exactly B after it, whatever the size of the journal batches is.
    /// </summary>
    /// <param name="batchSize">The files whose journal lines are written together.</param>
    /// <returns>The task.</returns>
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(JournaledUpdateApplier.DefaultJournalBatchSize)]
    [Category("Slow")]
    public async Task SurvivesACutAtEveryStepAsync(int batchSize)
    {
        var all = await RecordStepsAsync().ConfigureAwait(false);
        var commit = all.FindIndex(step => step.Step == ApplyStep.Commit) + 1;
        Assert.That(
            all.Select(step => step.Step).Distinct(),
            Is.EquivalentTo(new[]
            {
                ApplyStep.Begin, ApplyStep.Backup, ApplyStep.Place, ApplyStep.Delete, ApplyStep.Commit,
                ApplyStep.IndexSaved, ApplyStep.Cleanup, ApplyStep.End, ApplyStep.CloseJournal,
            }));
        var recoverySteps = new HashSet<ApplyStep>();

        var interruptedRecoveries = 0;
        for (var cut = 1; cut <= all.Count; cut++)
        {
            var expected = cut == 1
                ? JournalRecovery.NothingToDo
                : cut <= commit ? JournalRecovery.RolledBack : JournalRecovery.RolledForward;

            // Recovery cut 0 lets the recovery run; the others cut it before its first, second, ... step.
            var recoveryWasCut = true;
            for (var recoveryCut = 0; recoveryCut <= 1 || recoveryWasCut; recoveryCut++)
            {
                var message = $"apply cut {cut} ({all[cut - 1]}), recovery cut {recoveryCut}";
                await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
                var injector = new CuttingInjector(cut);
                Assert.That(
                    async () => await scenario.Engine.Applier(injector, batchSize).ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false),
                    Throws.TypeOf<PowerCutException>(),
                    message);

                var recovery = new CuttingInjector(recoveryCut);
                recoveryWasCut = false;
                try
                {
                    var result = await scenario.Engine.Applier(recovery).RecoverAsync(CancellationToken.None).ConfigureAwait(false);
                    Assert.That(result, Is.EqualTo(expected), message);
                }
                catch (PowerCutException)
                {
                    recoveryWasCut = true;
                    interruptedRecoveries++;
                    await scenario.Engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false);
                }

                recoverySteps.UnionWith(recovery.Steps.Select(step => step.Step));
                var again = await scenario.Engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false);

                Assert.That(again, Is.EqualTo(JournalRecovery.NothingToDo), message);
                if (cut <= commit)
                {
                    await scenario.AssertInstalledAsync(UpdateScenario.VersionA, 20).ConfigureAwait(false);
                }
                else
                {
                    await scenario.AssertInstalledAsync(UpdateScenario.VersionB, 21).ConfigureAwait(false);
                }

                scenario.AssertClean();
            }
        }

        await TestContext.Out.WriteLineAsync($"{all.Count} apply steps, {interruptedRecoveries} interrupted recoveries").ConfigureAwait(false);
        Assert.That(interruptedRecoveries, Is.GreaterThan(all.Count));
        Assert.That(
            recoverySteps,
            Is.SupersetOf(new[] { ApplyStep.UndoPlace, ApplyStep.UndoBackup, ApplyStep.IndexSaved, ApplyStep.Cleanup, ApplyStep.CloseJournal }));
    }

    /// <summary>The recovery says what it did, and a second one finds nothing.</summary>
    /// <param name="step">Where the power is cut.</param>
    /// <param name="expected">The expected result.</param>
    /// <returns>The task.</returns>
    [TestCase("Begin", JournalRecovery.NothingToDo)]
    [TestCase("Backup", JournalRecovery.RolledBack)]
    [TestCase("Commit", JournalRecovery.RolledBack)]
    [TestCase("IndexSaved", JournalRecovery.RolledForward)]
    [TestCase("CloseJournal", JournalRecovery.RolledForward)]
    public async Task ReportsTheRecoveryAsync(string step, JournalRecovery expected)
    {
        var cut = (await RecordStepsAsync().ConfigureAwait(false)).FindIndex(item => item.Step.ToString() == step) + 1;
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        Assert.That(
            async () => await scenario.Engine.Applier(new CuttingInjector(cut)).ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false),
            Throws.TypeOf<PowerCutException>());

        Assert.That(await scenario.Engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false), Is.EqualTo(expected));
        Assert.That(await scenario.Engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false), Is.EqualTo(JournalRecovery.NothingToDo));
    }

    /// <summary>A step whose line is written but which happened only half is undone too.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SurvivesACutInTheMiddleOfACopyAsync()
    {
        var all = await RecordStepsAsync().ConfigureAwait(false);
        var places = Enumerable.Range(1, all.Count).Where(number => all[number - 1].Step == ApplyStep.Place);
        foreach (var cut in places)
        {
            await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
            Assert.That(
                async () => await scenario.Engine.Applier(new CuttingInjector(cut)).ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false),
                Throws.TypeOf<PowerCutException>());
            var target = scenario.Engine.Install.GamePath(all[cut - 1].Path!);
            if (!File.Exists(target) && !Directory.Exists(target))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                await File.WriteAllTextAsync(target, "hal").ConfigureAwait(false);
            }

            await scenario.Engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false);

            await scenario.AssertInstalledAsync(UpdateScenario.VersionA, 20).ConfigureAwait(false);
            scenario.AssertClean();
        }
    }

    /// <summary>The lines of a whole batch are on disk before its first file moves.</summary>
    /// <param name="batchSize">The files whose journal lines are written together.</param>
    /// <param name="expected">The lines on disk at the first move: Begin and the first batch.</param>
    /// <returns>The task.</returns>
    [TestCase(1, 2)]
    [TestCase(JournaledUpdateApplier.DefaultJournalBatchSize, 3)]
    public async Task WritesTheLinesOfABatchBeforeItsStepsAsync(int batchSize, int expected)
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        var lines = new List<int>();
        var injector = new CallbackInjector((step, _) =>
        {
            if (step is ApplyStep.Backup or ApplyStep.Place or ApplyStep.Delete)
            {
                lines.Add(ReadJournal(scenario).Count(character => character == '\n'));
            }
        });

        await scenario.Engine.Applier(injector, batchSize).ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false);

        // With batches of one file, the first batch is the one deletion which is in the way of a new file.
        Assert.That(lines[0], Is.EqualTo(expected));
        await scenario.AssertInstalledAsync(UpdateScenario.VersionB, 21).ConfigureAwait(false);
    }

    /// <summary>
    /// The power fails while the lines of a batch are written: whatever part of them reached the disk, none of the
    /// steps happened, and the recovery gives A.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    [Category("Slow")]
    public async Task SurvivesACutWhileABatchIsWrittenAsync()
    {
        var all = await RecordStepsAsync().ConfigureAwait(false);
        var firstPlacing = all.FindIndex(step => step.Step == ApplyStep.Backup) + 1;
        var length = 0;
        for (var kept = 0; kept == 0 || kept < length; kept += 7)
        {
            await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
            Assert.That(
                async () => await scenario.Engine.Applier(new CuttingInjector(firstPlacing)).ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false),
                Throws.TypeOf<PowerCutException>());
            var journal = await File.ReadAllBytesAsync(scenario.Engine.Layout.JournalPath).ConfigureAwait(false);

            // Everything up to the lines of the batch of the new files is on disk; of those, only a part is.
            var start = Encoding.UTF8.GetString(journal).IndexOf("{\"step\":\"Backup\"", StringComparison.Ordinal);
            length = journal.Length - start;
            await File.WriteAllBytesAsync(scenario.Engine.Layout.JournalPath, journal[..(start + Math.Min(kept, length))]).ConfigureAwait(false);

            await scenario.Engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false);

            await scenario.AssertInstalledAsync(UpdateScenario.VersionA, 20).ConfigureAwait(false);
            scenario.AssertClean();
        }
    }

    /// <summary>A file which is briefly in use, as right after a launcher was killed, only delays the recovery.</summary>
    /// <param name="inUse">The file which another process holds.</param>
    /// <returns>The task.</returns>
    [TestCase("journal")]
    [TestCase("backup")]
    public async Task RecoveryWaitsForAFileInUseAsync(string inUse)
    {
        await using var scenario = await CutBeforeTheCommitAsync().ConfigureAwait(false);
        var path = inUse == "journal"
            ? scenario.Engine.Layout.JournalPath
            : Directory.EnumerateFiles(scenario.Engine.Layout.BackupDirectory, "Main.exe", SearchOption.AllDirectories).Single();
        var delays = new List<TimeSpan>();
        using var holder = new FileStream(path, FileMode.Open, FileAccess.Read, inUse == "journal" ? FileShare.None : FileShare.Read);
        var applier = scenario.Engine.Applier(delayAsync: (delay, _) =>
        {
            delays.Add(delay);
            if (delays.Count == 3)
            {
                holder.Dispose();
            }

            return Task.CompletedTask;
        });

        var result = await applier.RecoverAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo(JournalRecovery.RolledBack));
        Assert.That(delays.Select(delay => delay.TotalMilliseconds), Is.EqualTo(new double[] { 100, 200, 400 }));
        await scenario.AssertInstalledAsync(UpdateScenario.VersionA, 20).ConfigureAwait(false);
        scenario.AssertClean();
    }

    /// <summary>A file which stays in use ends the recovery after about five seconds, and the journal stays.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RecoveryGivesUpOnAFileWhichStaysInUseAsync()
    {
        await using var scenario = await CutBeforeTheCommitAsync().ConfigureAwait(false);
        var waited = TimeSpan.Zero;
        var applier = scenario.Engine.Applier(delayAsync: (delay, _) =>
        {
            waited += delay;
            return Task.CompletedTask;
        });

        using (new FileStream(scenario.Engine.Layout.JournalPath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.That(
                async () => await applier.RecoverAsync(CancellationToken.None).ConfigureAwait(false),
                Throws.InstanceOf<IOException>());
        }

        Assert.That(waited.TotalSeconds, Is.InRange(5, 6));
        Assert.That(File.Exists(scenario.Engine.Layout.JournalPath), Is.True);
        Assert.That(
            await scenario.Engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false),
            Is.EqualTo(JournalRecovery.RolledBack));
    }

    /// <summary>A line which is cut off, nonsense or points outside ends the journal without any effect.</summary>
    /// <param name="line">The last line.</param>
    /// <param name="complete">Whether the line has its line break.</param>
    /// <returns>The task.</returns>
    [TestCase("{\"step\":\"Backup\",\"pa", false)]
    [TestCase("{\"step\":\"Commit\"}", false)]
    [TestCase("garbage", true)]
    [TestCase("null", true)]
    [TestCase("{\"step\":\"Place\",\"path\":\"../outside.txt\",\"sha256\":\"x\"}", true)]
    [TestCase("{\"step\":\"Backup\",\"path\":\"C:/Windows/win.ini\"}", true)]
    [TestCase("{\"step\":\"Commit\"}", true)]
    [TestCase("{\"step\":\"Commit\",\"index\":{\"sequence\":1,\"version\":\"1\",\"manifestPayloadSha256\":\"x\",\"files\":[]}}", true)]
    [TestCase("{\"step\":\"Begin\",\"sequence\":5}", true)]
    [TestCase("{\"step\":99}", true)]
    public async Task IgnoresAnInvalidEndAsync(string line, bool complete)
    {
        var all = await RecordStepsAsync().ConfigureAwait(false);
        var cut = all.FindLastIndex(step => step.Step == ApplyStep.Place) + 1;
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        Assert.That(
            async () => await scenario.Engine.Applier(new CuttingInjector(cut)).ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false),
            Throws.TypeOf<PowerCutException>());
        await File.AppendAllTextAsync(scenario.Engine.Layout.JournalPath, complete ? line + "\n" : line).ConfigureAwait(false);

        Assert.That(await scenario.Engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false), Is.EqualTo(JournalRecovery.RolledBack));

        await scenario.AssertInstalledAsync(UpdateScenario.VersionA, 20).ConfigureAwait(false);
        scenario.AssertClean();
    }

    /// <summary>A journal without a complete first line is removed.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RemovesAnEmptyJournalAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        await File.WriteAllTextAsync(scenario.Engine.Layout.JournalPath, "{\"step\":\"Beg").ConfigureAwait(false);

        Assert.That(await scenario.Engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false), Is.EqualTo(JournalRecovery.NothingToDo));

        scenario.AssertClean();
        await scenario.AssertInstalledAsync(UpdateScenario.VersionA, 20).ConfigureAwait(false);
    }

    /// <summary>A plan is not applied over an interrupted apply; after the recovery a new plan works.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RefusesToApplyOverAnInterruptedApplyAsync()
    {
        var all = await RecordStepsAsync().ConfigureAwait(false);
        var cut = all.FindIndex(step => step.Step == ApplyStep.Commit) + 1;
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        Assert.That(
            async () => await scenario.Engine.Applier(new CuttingInjector(cut)).ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false),
            Throws.TypeOf<PowerCutException>());
        var journal = await File.ReadAllBytesAsync(scenario.Engine.Layout.JournalPath).ConfigureAwait(false);

        Assert.That(
            async () => await scenario.Engine.Applier().ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false),
            Throws.TypeOf<InvalidOperationException>());
        Assert.That(await File.ReadAllBytesAsync(scenario.Engine.Layout.JournalPath).ConfigureAwait(false), Is.EqualTo(journal));

        await scenario.Engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false);
        await scenario.Engine.UpdateAsync(scenario.Plan.Target).ConfigureAwait(false);

        await scenario.AssertInstalledAsync(UpdateScenario.VersionB, 21).ConfigureAwait(false);
        scenario.AssertClean();
    }

    /// <summary>A file which cannot be moved leaves A after the recovery.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RollsBackAfterARealFailureAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        using (new FileStream(scenario.Engine.Install.GamePath("Main.exe"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.That(
                async () => await scenario.Engine.Applier().ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false),
                Throws.InstanceOf<IOException>());
        }

        await scenario.Engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false);

        await scenario.AssertInstalledAsync(UpdateScenario.VersionA, 20).ConfigureAwait(false);
        scenario.AssertClean();
    }

    /// <summary>Read-only files and an old backup of the same sequence do not disturb a repair.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RepairsTheInstalledVersionAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        await scenario.Engine.Applier().ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false);
        var changed = scenario.Engine.Install.GamePath("Data/change.bin");
        await File.WriteAllTextAsync(changed, "broken").ConfigureAwait(false);
        File.SetAttributes(changed, FileAttributes.ReadOnly);
        File.Delete(scenario.Engine.Install.GamePath("new/copy.bin"));
        var stale = Path.Combine(scenario.Engine.Layout.BackupDirectory, "21", "Data");
        Directory.CreateDirectory(stale);
        await File.WriteAllTextAsync(Path.Combine(stale, "change.bin"), "stale").ConfigureAwait(false);

        var plan = await scenario.Engine.UpdateAsync(scenario.Plan.Target, ScanMode.Full).ConfigureAwait(false);

        Assert.That(plan.ToFetch, Has.Count.EqualTo(2));
        Assert.That(plan.RepairedCount, Is.EqualTo(2));
        await scenario.AssertInstalledAsync(UpdateScenario.VersionB, 21).ConfigureAwait(false);
        scenario.AssertClean();
    }

    /// <summary>
    /// Each activity reports its start, about every 100 files and its end, in order. Files which share a content
    /// count one each.
    /// </summary>
    /// <param name="batchSize">The files whose journal lines are written together.</param>
    /// <returns>The task.</returns>
    [TestCase(1)]
    [TestCase(JournaledUpdateApplier.DefaultJournalBatchSize)]
    public async Task ReportsTheProgressAsync(int batchSize)
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        var files = Enumerable.Range(0, 249).ToDictionary(number => $"Data/{number}.bin", number => $"content {number % 230}");
        files["Main.exe"] = "MZ";
        var plan = await engine.PlanAsync(engine.Publish(UpdateScenario.Manifest(engine, files, 20))).ConfigureAwait(false);
        var staged = await engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);
        var reports = new RecordedProgress();

        await engine.Applier(batchSize: batchSize).ApplyAsync(plan, staged, reports, CancellationToken.None).ConfigureAwait(false);

        var verifying = reports.Items.TakeWhile(item => item.Activity == ApplyActivity.Verifying).ToList();
        var installing = reports.Items.Skip(verifying.Count).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(reports.Items.Select(item => item.FilesTotal), Has.All.EqualTo(250));
            Assert.That(verifying[0].FilesDone, Is.Zero);
            Assert.That(verifying.Select(item => item.FilesDone), Is.Ordered.Ascending.And.Unique);
            Assert.That(verifying[^1].FilesDone, Is.EqualTo(250));
            Assert.That(verifying, Has.Count.InRange(3, 4));
            Assert.That(installing.Select(item => item.Activity), Has.All.EqualTo(ApplyActivity.Installing));
            Assert.That(installing.Select(item => item.FilesDone), Is.EqualTo(new[] { 0, 100, 200, 250 }));
        });
    }

    /// <summary>A plan which only deletes files has nothing to count.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ReportsNothingWithoutFilesToFetchAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        var fewer = new Dictionary<string, string>(UpdateScenario.VersionA, StringComparer.OrdinalIgnoreCase);
        fewer.Remove("gone/deep/old.bin");
        var plan = await scenario.Engine.PlanAsync(
            scenario.Engine.Publish(UpdateScenario.Manifest(scenario.Engine, fewer, 22))).ConfigureAwait(false);
        var reports = new RecordedProgress();

        await scenario.Engine.Applier()
            .ApplyAsync(plan, new StagedSet(new Dictionary<ManifestPath, string>()), reports, CancellationToken.None)
            .ConfigureAwait(false);

        Assert.That(plan.ToDelete, Is.Not.Empty);
        Assert.That(reports.Items, Is.Empty);
        await scenario.AssertInstalledAsync(fewer, 22).ConfigureAwait(false);
    }

    /// <summary>A new version without changed files only updates the index.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UpdatesTheIndexWithoutFileChangesAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        var same = scenario.Engine.Publish(UpdateScenario.Manifest(scenario.Engine, UpdateScenario.VersionA, 22));

        var plan = await scenario.Engine.UpdateAsync(same).ConfigureAwait(false);

        Assert.That(plan.IsEmpty, Is.True);
        await scenario.AssertInstalledAsync(UpdateScenario.VersionA, 22).ConfigureAwait(false);
    }

    /// <summary>Files which are not part of any version stay.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task KeepsExtraFilesAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        scenario.Engine.Install.WriteGameFile("gone/deep/screenshot.jpg", TestContent.Text("mine"));

        await scenario.Engine.Applier().ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false);

        Assert.That(File.Exists(scenario.Engine.Install.GamePath("gone/deep/screenshot.jpg")), Is.True);
    }

    /// <summary>Nothing changes while the game runs.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RefusesWhileTheGameRunsAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        scenario.Engine.Processes.Setup(mock => mock.FindRunning(scenario.Engine.Layout.GameDirectory)).Returns([4321]);

        var error = Assert.ThrowsAsync<GameRunningException>(
            async () => await scenario.Engine.Applier().ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false))!;

        Assert.That(error.ProcessId, Is.EqualTo(4321));
        scenario.AssertClean();
        await scenario.AssertInstalledAsync(UpdateScenario.VersionA, 20).ConfigureAwait(false);
    }

    /// <summary>A recovery waits for the game to end too.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DoesNotRecoverWhileTheGameRunsAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        Assert.That(
            async () => await scenario.Engine.Applier(new CuttingInjector(4)).ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false),
            Throws.TypeOf<PowerCutException>());
        scenario.Engine.Processes.Setup(mock => mock.FindRunning(It.IsAny<string>())).Returns([7]);

        Assert.That(
            async () => await scenario.Engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false),
            Throws.TypeOf<GameRunningException>());
        Assert.That(File.Exists(scenario.Engine.Layout.JournalPath), Is.True);
    }

    /// <summary>Only complete, correct staged files are accepted.</summary>
    /// <param name="problem">What is wrong.</param>
    /// <returns>The task.</returns>
    [TestCase("missing entry")]
    [TestCase("missing file")]
    [TestCase("wrong content")]
    [TestCase("outside the staged folder")]
    public async Task RefusesUnverifiedFilesAsync(string problem)
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        var path = scenario.Plan.ToFetch[^1].Path;
        var paths = new Dictionary<ManifestPath, string>(scenario.Staged.FullPaths);
        switch (problem)
        {
            case "missing entry":
                paths.Remove(path);
                break;
            case "missing file":
                File.Delete(paths[path]);
                break;
            case "wrong content":
                await File.WriteAllTextAsync(paths[path], "tampered").ConfigureAwait(false);
                break;
            default:
                var elsewhere = Path.Combine(scenario.Engine.Install.Root, "elsewhere");
                File.Copy(paths[path], elsewhere);
                paths[path] = elsewhere;
                break;
        }

        Assert.That(
            async () => await scenario.Engine.Applier().ApplyAsync(scenario.Plan, new StagedSet(paths), null, CancellationToken.None).ConfigureAwait(false),
            Throws.InstanceOf<Exception>());

        scenario.AssertClean();
        await scenario.AssertInstalledAsync(UpdateScenario.VersionA, 20).ConfigureAwait(false);
    }

    /// <summary>A cancelled apply does not start.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task CancellationBeforeTheStartChangesNothingAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);

        Assert.That(
            async () => await scenario.Engine.Applier().ApplyAsync(scenario.Plan, scenario.Staged, null, new CancellationToken(true)).ConfigureAwait(false),
            Throws.InstanceOf<OperationCanceledException>());

        scenario.AssertClean();
        await scenario.AssertInstalledAsync(UpdateScenario.VersionA, 20).ConfigureAwait(false);
    }

    /// <summary>A junction in the game folder is not followed: nothing outside changes.</summary>
    /// <param name="folder">The folder which becomes a junction.</param>
    /// <param name="file">The file which the update would change or delete there.</param>
    /// <returns>The task.</returns>
    [TestCase("Data", "change.bin")]
    [TestCase("gone", "deep/old.bin")]
    public async Task DoesNotFollowAJunctionInTheGameFolderAsync(string folder, string file)
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        var outside = Path.Combine(scenario.Engine.Install.Root, "outside");
        Directory.Move(scenario.Engine.Install.GamePath(folder), outside);
        Junction.Create(scenario.Engine.Install.GamePath(folder), outside);
        var before = await File.ReadAllTextAsync(Path.Combine(outside, file)).ConfigureAwait(false);

        Assert.That(
            async () => await scenario.Engine.Applier().ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false),
            Throws.InstanceOf<UnsafePathException>());
        await scenario.Engine.Applier().RecoverAsync(CancellationToken.None).AsTask().ContinueWith(_ => { }, TaskScheduler.Default).ConfigureAwait(false);

        Assert.That(await File.ReadAllTextAsync(Path.Combine(outside, file)).ConfigureAwait(false), Is.EqualTo(before));
        Assert.That(Directory.GetFiles(outside, "*", SearchOption.AllDirectories), Has.Length.EqualTo(1));
    }

    /// <summary>A recovery does not follow a junction which appeared after the cut.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RecoveryDoesNotFollowAJunctionAsync()
    {
        var all = await RecordStepsAsync().ConfigureAwait(false);
        var cut = all.FindIndex(step => step.Step == ApplyStep.Commit) + 1;
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        Assert.That(
            async () => await scenario.Engine.Applier(new CuttingInjector(cut)).ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false),
            Throws.TypeOf<PowerCutException>());
        var outside = Path.Combine(scenario.Engine.Install.Root, "outside");
        Directory.Move(scenario.Engine.Install.GamePath("new"), outside);
        Junction.Create(scenario.Engine.Install.GamePath("new"), outside);

        Assert.That(
            async () => await scenario.Engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false),
            Throws.InstanceOf<UnsafePathException>());

        Assert.That(Directory.GetFiles(outside), Has.Length.EqualTo(2));
    }

    /// <summary>A junction as backup folder is refused.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DoesNotBackUpThroughAJunctionAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        var outside = Path.Combine(scenario.Engine.Install.Root, "outside");
        Junction.Create(scenario.Engine.Layout.BackupDirectory, outside);
        Directory.CreateDirectory(Path.Combine(outside, "21"));
        await File.WriteAllTextAsync(Path.Combine(outside, "21", "precious"), "keep").ConfigureAwait(false);

        Assert.That(
            async () => await scenario.Engine.Applier().ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false),
            Throws.InstanceOf<UnsafePathException>());

        Assert.That(File.Exists(Path.Combine(outside, "21", "precious")), Is.True);
        await scenario.AssertInstalledAsync(UpdateScenario.VersionA, 20).ConfigureAwait(false);
    }

    private static async Task<List<(ApplyStep Step, string? Path)>> RecordStepsAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        var recorder = new CuttingInjector();
        await scenario.Engine.Applier(recorder).ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false);
        return recorder.Steps;
    }

    private static async Task<UpdateScenario> CutBeforeTheCommitAsync()
    {
        var cut = (await RecordStepsAsync().ConfigureAwait(false)).FindIndex(step => step.Step == ApplyStep.Commit) + 1;
        var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        Assert.That(
            async () => await scenario.Engine.Applier(new CuttingInjector(cut)).ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).ConfigureAwait(false),
            Throws.TypeOf<PowerCutException>());
        return scenario;
    }

    // The applier still has the journal open for writing.
    private static string ReadJournal(UpdateScenario scenario)
    {
        using var stream = new FileStream(scenario.Engine.Layout.JournalPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private sealed class RecordedProgress : IProgress<ApplyProgress>
    {
        public List<ApplyProgress> Items { get; } = [];

        // Without a lock: the applier promises to report one at a time.
        public void Report(ApplyProgress value) => this.Items.Add(value);
    }

    private sealed class CallbackInjector(Action<ApplyStep, string?> callback) : IApplyFaultInjector
    {
        public void BeforeStep(ApplyStep step, string? path) => callback(step, path);
    }
}
