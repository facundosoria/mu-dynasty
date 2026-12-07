// <copyright file="CheatFileAttackTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Attacks;

using Microsoft.Extensions.Logging.Abstractions;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.Core.Tests.EndToEnd;
using MuDynasty.Launcher.Core.Tests.Integrity;
using MuDynasty.Launcher.Core.Tests.Launch;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>A7, A9 and A10: what a cheater changes in the installation or around the launcher.</summary>
[TestFixture]
[Category("Attack")]
[Category("Slow")]
[Platform("Win")]
public class CheatFileAttackTests
{
    /// <summary>A7: a planted proxy library or redirection blocks "Play".</summary>
    /// <param name="path">The planted file, relative to the game folder; a folder when it ends with '/'.</param>
    /// <returns>The task.</returns>
    [TestCase("dinput8.dll")]
    [TestCase("opengl32.dll")]
    [TestCase("version.dll")]
    [TestCase("VERSION.DLL")]
    [TestCase("Data/winmm.dll")]
    [TestCase("hack.asi")]
    [TestCase("Main.exe.local/")]
    [TestCase("Main.exe.local")]
    [TestCase("Data/FakeGame.dll.local/x.txt")]
    [TestCase("Main.exe:payload")]
    [TestCase("FakeGame.dll:payload")]
    [TestCase("Data:payload")]
    [TestCase("disguised.dat")]
    public async Task A7APlantedFileBlocksPlayAsync(string path)
    {
        await using var harness = await AttackHarness.InstallAsync().ConfigureAwait(false);
        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        TestLinks.RequireNtfs(harness.Install);
        var full = harness.Install.GamePath(path.TrimEnd('/'));
        if (path.EndsWith('/'))
        {
            Directory.CreateDirectory(full);
        }
        else
        {
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            await File.WriteAllBytesAsync(full, "MZ planted"u8.ToArray()).ConfigureAwait(false);
        }

        await workflow.PressAsync().ConfigureAwait(false);

        AssertBlocked(workflow, harness);
    }

    /// <summary>A7: hiding the planted library does not hide it from the launcher.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A7AHiddenSystemReadOnlyLibraryBlocksPlayAsync()
    {
        await using var harness = await AttackHarness.InstallAsync().ConfigureAwait(false);
        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        var full = harness.Install.GamePath("dinput8.dll");
        await File.WriteAllBytesAsync(full, "MZ"u8.ToArray()).ConfigureAwait(false);
        File.SetAttributes(full, FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReadOnly);
        try
        {
            await workflow.PressAsync().ConfigureAwait(false);

            AssertBlocked(workflow, harness);
        }
        finally
        {
            // The harness removes the game folder afterwards.
            File.SetAttributes(full, FileAttributes.Normal);
        }
    }

    /// <summary>A7: a junction in the game folder blocks "Play" and is not followed.</summary>
    /// <param name="link">The junction.</param>
    /// <returns>The task.</returns>
    [TestCase("plugins")]
    [TestCase("Data")]
    public async Task A7AJunctionBlocksPlayAsync(string link)
    {
        await using var harness = await AttackHarness.InstallAsync().ConfigureAwait(false);
        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        TestLinks.RequireNtfs(harness.Install);
        var outside = TestLinks.CreateOutsideFolder(harness.Install);
        var full = harness.Install.GamePath(link);
        if (Directory.Exists(full))
        {
            Directory.Delete(full, recursive: true);
        }

        TestLinks.CreateJunction(full, outside);

        await workflow.PressAsync().ConfigureAwait(false);

        AssertBlocked(workflow, harness);
        TestLinks.AssertUntouched(outside);
    }

    /// <summary>A7: an extra file which the launcher cannot read stops it instead of being skipped.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A7AnExtraFileHeldClosedStopsPlayAsync()
    {
        await using var harness = await AttackHarness.InstallAsync().ConfigureAwait(false);
        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        var full = harness.Install.GamePath("plugin.bin");
        await File.WriteAllBytesAsync(full, "MZ"u8.ToArray()).ConfigureAwait(false);
        using (new FileStream(full, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            await workflow.PressAsync().ConfigureAwait(false);
        }

        Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.Error));
        AttackHarness.AssertTheGameNeverStarted(harness);
    }

    /// <summary>A9: a critical file or program changed with its size and dates restored is repaired before the game starts.</summary>
    /// <param name="path">The changed file.</param>
    /// <returns>The task.</returns>
    [TestCase(AttackHarness.Critical)]
    [TestCase("Main.exe")]
    [TestCase("FakeGame.dll")]
    public async Task A9AChangeWithRestoredDateAndSizeIsRepairedBeforePlayAsync(string path)
    {
        await using var harness = await AttackHarness.InstallAsync().ConfigureAwait(false);
        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        var full = harness.Install.GamePath(path);
        var original = await File.ReadAllBytesAsync(full).ConfigureAwait(false);
        var (created, written) = (File.GetCreationTimeUtc(full), File.GetLastWriteTimeUtc(full));
        var changed = original.ToArray();
        changed[^1] ^= 0xFF;
        await File.WriteAllBytesAsync(full, changed).ConfigureAwait(false);
        File.SetCreationTimeUtc(full, created);
        File.SetLastWriteTimeUtc(full, written);

        await workflow.PressAsync().ConfigureAwait(false);

        // The game ran, so the check happened before it.
        await AttackHarness.ReportAsync(harness).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.Ready));
            Assert.That(workflow.Current.RepairedFiles, Is.EqualTo(1));
        });
        await FakeGame.RemoveAsync(harness.Install.Layout.GameDirectory).ConfigureAwait(false);
        Assert.That(File.Exists(full) ? await File.ReadAllBytesAsync(full).ConfigureAwait(false) : original, Is.EqualTo(original));
    }

    /// <summary>A9: a local index which claims that the changed file is right does not help.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A9AForgedIndexDoesNotHideAChangedCriticalFileAsync()
    {
        await using var harness = await AttackHarness.InstallAsync().ConfigureAwait(false);
        var full = harness.Install.GamePath(AttackHarness.Critical);
        var original = await File.ReadAllBytesAsync(full).ConfigureAwait(false);
        await File.WriteAllBytesAsync(full, new byte[original.Length]).ConfigureAwait(false);
        var index = await File.ReadAllTextAsync(harness.Install.Layout.IndexPath).ConfigureAwait(false);
        Assert.That(index, Does.Contain("Item.bmd"));
        var store = new JsonLocalIndexStore(
            harness.Install.Layout, NullLogger<JsonLocalIndexStore>.Instance);
        var current = (await store.LoadAsync(CancellationToken.None).ConfigureAwait(false))!;
        var files = current.Files.ToDictionary();
        var item = ManifestPath.Create(AttackHarness.Critical);
        files[item] = files[item] with { Size = original.Length, LastWriteTimeUtc = File.GetLastWriteTimeUtc(full) };
        await store.SaveAsync(current with { Files = files }, CancellationToken.None).ConfigureAwait(false);

        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.UpdateAvailable));
        await workflow.PressAsync().ConfigureAwait(false);

        Assert.That(await File.ReadAllBytesAsync(full).ConfigureAwait(false), Is.EqualTo(original));
    }

    /// <summary>A10: the variables which steer the client do not pass through the launcher, in any spelling.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A10ClientVariablesOfTheLauncherDoNotReachTheGameAsync()
    {
        string[] names = ["MU_USER_FOLDER", "MU_CONFIG_PATH", "mu_control_socket", "Mu_Login_Ticket"];
        await using var harness = await AttackHarness.InstallAsync().ConfigureAwait(false);
        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        foreach (var name in names)
        {
            Environment.SetEnvironmentVariable(name, "attacker");
        }

        try
        {
            await workflow.PressAsync().ConfigureAwait(false);
            var report = await AttackHarness.ReportAsync(harness).ConfigureAwait(false);

            Assert.That(report, Has.None.StartsWith("env=MU_").IgnoreCase);
        }
        finally
        {
            foreach (var name in names)
            {
                Environment.SetEnvironmentVariable(name, null);
            }
        }
    }

    private static void AssertBlocked(ILauncherWorkflow workflow, LauncherHarness harness)
    {
        Assert.Multiple(() =>
        {
            Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.BlockedByExtraFiles));
            Assert.That(workflow.Current.Action, Is.EqualTo(PrimaryAction.Review));
            Assert.That(workflow.Current.ExtraFiles.Select(finding => finding.Action), Does.Contain(ExtraFileAction.Block));
        });
        AttackHarness.AssertTheGameNeverStarted(harness);
    }
}
