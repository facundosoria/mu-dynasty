// <copyright file="JournalAndQuarantineAttackTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Attacks;

using System.Text.Json;
using MuDynasty.Launcher.Core.Apply;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Tests.Integrity;
using MuDynasty.Launcher.Core.Tests.Transfer;
using MuDynasty.Launcher.TestKit;

/// <summary>A12 and A22: files of the launcher's own state which point outside of the installation.</summary>
[TestFixture]
[Category("Attack")]
[Platform("Win")]
public class JournalAndQuarantineAttackTests
{
    private const string Canary = "canary.txt";
    private const string Sha = "0000000000000000000000000000000000000000000000000000000000000000";

    /// <summary>A12: a journal which names paths outside of the game changes nothing outside of the installation.</summary>
    /// <param name="template">The hostile path.</param>
    /// <returns>The task.</returns>
    [TestCaseSource(nameof(HostilePaths))]
    public async Task A12AHostileJournalTouchesNothingOutsideAsync(string template)
    {
        foreach (var committed in new[] { false, true })
        {
            await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
            var canaries = PlantCanaries(engine);
            var outside = Path.Combine(engine.Install.Root, Canary);
            var path = template.Replace("{outside-forward}", outside.Replace('\\', '/'), StringComparison.Ordinal)
                .Replace("{outside}", outside, StringComparison.Ordinal);
            List<object> lines = [new { step = "Begin", sequence = 1 }];
            foreach (var step in new[] { "Delete", "Backup", "Place" })
            {
                lines.Add(new { step, path, sha256 = step == "Place" ? Sha : null });
            }

            if (committed)
            {
                lines.Add(new { step = "Commit", index = new { sequence = 1, version = "1.0.0", manifestPayloadSha256 = Sha, files = Array.Empty<object>() } });
            }

            await WriteJournalAsync(engine, lines).ConfigureAwait(false);

            await engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false);

            AssertUntouched(canaries);
        }
    }

    /// <summary>A12: the same journal with an honest path is carried out, so the refusals above are about the path.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A12ControlAnHonestJournalIsRecoveredAsync()
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        engine.Install.WriteGameFile("Data/placed.bmd", "placed by the interrupted apply"u8.ToArray());
        await WriteJournalAsync(
            engine, [new { step = "Begin", sequence = 1 }, new { step = "Place", path = "Data/placed.bmd", sha256 = Sha }])
            .ConfigureAwait(false);

        var result = await engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo(JournalRecovery.RolledBack));
        Assert.That(File.Exists(engine.Install.GamePath("Data/placed.bmd")), Is.False);
    }

    /// <summary>A12: the sequence of the journal names the backup folder, so it cannot be negative or text.</summary>
    /// <param name="sequence">The value.</param>
    /// <returns>The task.</returns>
    [TestCase("-1")]
    [TestCase("\"../../..\"")]
    [TestCase("1e400")]
    public async Task A12AHostileSequenceTouchesNothingAsync(string sequence)
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        var canaries = PlantCanaries(engine);
        var journal = $"{{\"step\":\"Begin\",\"sequence\":{sequence}}}\n{{\"step\":\"Delete\",\"path\":\"{Canary}\"}}\n";
        await File.WriteAllTextAsync(engine.Layout.JournalPath, journal).ConfigureAwait(false);

        await engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false);

        AssertUntouched(canaries);
    }

    /// <summary>A12: a junction where the backups are does not lead the recovery outside.</summary>
    /// <param name="folder">The folder which becomes a junction, relative to the installation.</param>
    /// <returns>The task.</returns>
    [TestCase("state/backup")]
    [TestCase("state/backup/1")]
    [TestCase("game")]
    public async Task A12AJunctionUnderTheRecoveryIsNotFollowedAsync(string folder)
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        TestLinks.RequireNtfs(engine.Install);
        var outside = TestLinks.CreateOutsideFolder(engine.Install);
        var link = Path.Combine(engine.Layout.Root, folder.Replace('/', Path.DirectorySeparatorChar));
        if (Directory.Exists(link))
        {
            Directory.Delete(link, recursive: true);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        TestLinks.CreateJunction(link, outside);
        await WriteJournalAsync(
            engine,
            [new { step = "Begin", sequence = 1 }, new { step = "Place", path = "keep.dll", sha256 = Sha }, new { step = "Delete", path = "keep.dll" }])
            .ConfigureAwait(false);

        try
        {
            await engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (IOException)
        {
            // Refusing the link is the right answer.
        }

        TestLinks.AssertUntouched(outside);
    }

    /// <summary>A22: the quarantine does not move or delete anything through a junction in its own folders.</summary>
    /// <param name="folder">The folder which becomes a junction, relative to the installation.</param>
    /// <returns>The task.</returns>
    [TestCase("state/quarantine")]
    [TestCase("state")]
    public async Task A22AJunctionAsQuarantineMovesNothingOutsideAsync(string folder)
    {
        using var install = new TempInstall([("hack.dll", "MZ hack"u8.ToArray())]);
        TestLinks.RequireNtfs(install);
        var outside = TestLinks.CreateOutsideFolder(install);
        var link = Path.Combine(install.Layout.Root, folder.Replace('/', Path.DirectorySeparatorChar));
        Directory.Delete(link, recursive: true);
        TestLinks.CreateJunction(link, outside);
        var quarantine = new FolderQuarantine(TimeProvider.System);
        var finding = new ExtraFileFinding("hack.dll", ExtraFileAction.Block, ExtraFileReason.BlockedPattern);

        Assert.ThrowsAsync<IOException>(
            async () => await quarantine.IsolateAsync(install.Layout, finding, CancellationToken.None).ConfigureAwait(false));
        var forged = new QuarantineEntry("20261201T000000-abcdef", "keep.dll", ExtraFileReason.BlockedPattern, TestClock.Now, 1);
        try
        {
            await quarantine.DeleteAsync(install.Layout, forged, CancellationToken.None).ConfigureAwait(false);
        }
        catch (IOException)
        {
            // Refusing the link is the right answer.
        }

        Assert.That(File.Exists(install.GamePath("hack.dll")), Is.True);
        TestLinks.AssertUntouched(outside);
    }

    /// <summary>A22: deleting an entry which is, or contains, a junction removes the link and nothing behind it.</summary>
    /// <param name="inside">Whether the junction is inside of the entry.</param>
    /// <returns>The task.</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task A22DeletingAnEntryNeverDeletesBehindAJunctionAsync(bool inside)
    {
        const string Id = "20261201T000000-abcdef";
        using var install = new TempInstall();
        TestLinks.RequireNtfs(install);
        var outside = TestLinks.CreateOutsideFolder(install);
        var entry = Path.Combine(install.Layout.QuarantineDirectory, Id);
        if (inside)
        {
            Directory.CreateDirectory(entry);
            TestLinks.CreateJunction(Path.Combine(entry, "content"), outside);
        }
        else
        {
            TestLinks.CreateJunction(entry, outside);
        }

        var forged = new QuarantineEntry(Id, "x", ExtraFileReason.ReparsePoint, TestClock.Now, 0);

        await new FolderQuarantine(TimeProvider.System).DeleteAsync(install.Layout, forged, CancellationToken.None).ConfigureAwait(false);

        Assert.That(Path.Exists(entry), Is.False);
        TestLinks.AssertUntouched(outside);
    }

    /// <summary>A22: forged ids and findings which point elsewhere are refused.</summary>
    /// <param name="path">The hostile id or path.</param>
    [TestCase("..")]
    [TestCase(@"..\..\outside")]
    [TestCase("../canary.txt")]
    [TestCase(@"C:\Windows")]
    [TestCase("20261201T000000-abcdef\n..")]
    public void A22AForgedIdOrFindingIsRefused(string path)
    {
        using var install = new TempInstall();
        var quarantine = new FolderQuarantine(TimeProvider.System);
        var entry = new QuarantineEntry(path, "x", ExtraFileReason.Unknown, TestClock.Now, 0);
        var finding = new ExtraFileFinding(path, ExtraFileAction.Block, ExtraFileReason.Unknown);

        Assert.ThrowsAsync<ArgumentException>(
            async () => await quarantine.DeleteAsync(install.Layout, entry, CancellationToken.None).ConfigureAwait(false));

        // A path with a line break is no valid name for Windows, which refuses it later.
        Assert.That(
            async () => await quarantine.IsolateAsync(install.Layout, finding, CancellationToken.None).ConfigureAwait(false),
            Throws.ArgumentException.Or.InstanceOf<IOException>());
    }

    // Canaries around the installation, where "../" and absolute paths would land.
    private static Dictionary<string, string> PlantCanaries(EngineHarness engine)
    {
        var canaries = new[]
        {
            Path.Combine(engine.Install.Root, Canary),
            Path.Combine(engine.Layout.Root, Canary),
            Path.Combine(engine.Layout.StateDirectory, Canary),
            Path.Combine(engine.Layout.BackupDirectory, Canary),
        }.ToDictionary(path => path, path => "untouched " + path);
        foreach (var (path, content) in canaries)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
        }

        return canaries;
    }

    private static void AssertUntouched(Dictionary<string, string> canaries)
    {
        Assert.Multiple(() =>
        {
            foreach (var (path, content) in canaries)
            {
                Assert.That(File.Exists(path) ? File.ReadAllText(path) : null, Is.EqualTo(content), path);
            }
        });
    }

    private static Task WriteJournalAsync(EngineHarness engine, IReadOnlyList<object> lines)
    {
        Assert.That(Enum.GetNames<ApplyStep>(), Does.Contain("Place"), "the journal writes the steps by name or number");
        var text = string.Concat(lines.Select(line => Serialize(line) + "\n"));
        return File.WriteAllTextAsync(engine.Layout.JournalPath, text);
    }

    // As the launcher writes it, so that only the hostile part of a line is unusual.
    private static string Serialize(object line)
    {
        var element = JsonSerializer.SerializeToElement(line);
        var entry = element.Deserialize(ApplyJsonContext.Default.JournalEntry)
            ?? throw new InvalidOperationException("The line is empty.");
        return JsonSerializer.Serialize(entry, ApplyJsonContext.Default.JournalEntry);
    }

    private static IEnumerable<string> HostilePaths()
    {
        yield return "../canary.txt";
        yield return "../../canary.txt";
        yield return "Data/../../canary.txt";
        yield return @"..\canary.txt";
        yield return "{outside}";
        yield return "{outside-forward}";
        yield return "canary.txt:stream";
    }
}
