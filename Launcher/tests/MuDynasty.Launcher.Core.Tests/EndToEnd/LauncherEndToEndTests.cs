// <copyright file="LauncherEndToEndTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.EndToEnd;

using System.Security.Cryptography;
using Microsoft.Extensions.DependencyInjection;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Tests.Launch;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;

// A test starts a download, cancels it and then awaits it.
#pragma warning disable VSTHRD003

/// <summary>The whole launcher: the real engine against a fake CDN, a temporary installation and the fake game.</summary>
[TestFixture]
[Category("Slow")]
public class LauncherEndToEndTests
{
    private const string Critical = "Data/Local/Item.bmd";
    private const long ReceivedBeforeClosing = 100 * 1024;

    /// <summary>Installs from nothing, updates to a new version, repairs a changed file on "Play" and starts the game.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task InstallsUpdatesRepairsAndPlaysAsync()
    {
        await using var harness = await LauncherHarness.StartAsync().ConfigureAwait(false);
        harness.Publish(harness.NewVersion("1.0.0", 20));

        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        AssertPhase(workflow, LauncherPhase.NotInstalled);
        await PressAsync(workflow).ConfigureAwait(false);
        AssertPhase(workflow, LauncherPhase.Ready);
        Assert.That(workflow.Current.ClientVersion, Is.EqualTo("1.0.0"));
        Assert.That(await ReadAsync(harness, Critical).ConfigureAwait(false), Is.EqualTo("item table of 1.0.0"));

        harness.Publish(harness.NewVersion("1.0.1", 21));
        workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        AssertPhase(workflow, LauncherPhase.UpdateAvailable);
        Assert.That(workflow.Current.ClientVersion, Is.EqualTo("1.0.0"));
        Assert.That(workflow.Current.Message?.Argument, Is.EqualTo("1.0.1"));
        await PressAsync(workflow).ConfigureAwait(false);
        AssertPhase(workflow, LauncherPhase.Ready);
        Assert.That(workflow.Current.ClientVersion, Is.EqualTo("1.0.1"));
        Assert.That(workflow.Current.RepairedFiles, Is.Zero, "an update is not a repair");

        await File.WriteAllTextAsync(harness.Install.GamePath(Critical), "item table of a cheat").ConfigureAwait(false);
        await PressAsync(workflow).ConfigureAwait(false);

        AssertPhase(workflow, LauncherPhase.Ready);
        Assert.That(workflow.Current.RepairedFiles, Is.EqualTo(1));
        Assert.That(await ReadAsync(harness, Critical).ConfigureAwait(false), Is.EqualTo("item table of 1.0.1"));
        var report = await FakeGame.ReportAsync(harness.Install.Layout.GameDirectory).ConfigureAwait(false);
        Assert.That(report, Is.EqualTo(new[] { "cwd=" + harness.Install.Layout.GameDirectory }));
        var config = await File.ReadAllTextAsync(Path.Combine(harness.ApplicationData, "MuMain", "MU Dynasty", "config.ini"))
            .ConfigureAwait(false);
        Assert.That(config, Does.Contain("ServerIP=play.mu-dynasty.invalid\r\nServerPort=44405"));

        // Nothing which the launcher wrote carries a mark of the web.
        Assert.That(
            harness.Install.SnapshotGame().Keys.Where(path => File.Exists(harness.Install.GamePath(path) + ":Zone.Identifier")),
            Is.Empty);
    }

    /// <summary>A game which ends with an error at once is checked completely at the next start.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AnEarlyCrashLeadsToAFullCheckAsync()
    {
        await using var harness = await LauncherHarness.StartAsync().ConfigureAwait(false);
        var version = harness.NewVersion("1.0.0", 20).AddFile("Data/model.bmd", "model"u8.ToArray());
        harness.Publish(version);
        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        await PressAsync(workflow).ConfigureAwait(false);
        FakeGame.Control(harness.Install.Layout.GameDirectory, exitCode: 3);

        // A data file changed with its size and date kept is only found by a full check.
        var model = harness.Install.GamePath("Data/model.bmd");
        var written = File.GetLastWriteTimeUtc(model);
        await File.WriteAllTextAsync(model, "cheat").ConfigureAwait(false);
        File.SetLastWriteTimeUtc(model, written);
        await PressAsync(workflow).ConfigureAwait(false);
        Assert.That(await ReadAsync(harness, "Data/model.bmd").ConfigureAwait(false), Is.EqualTo("cheat"));

        workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);

        AssertPhase(workflow, LauncherPhase.UpdateAvailable);
        Assert.That(workflow.Current.ClientVersion, Is.EqualTo("1.0.0"));
        Assert.That(workflow.Current.Message?.Argument, Is.EqualTo("1.0.0"), "a repair of the installed version");
    }

    /// <summary>A library planted next to the game blocks it until it is isolated.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task APlantedLibraryBlocksUntilIsolatedAsync()
    {
        await using var harness = await InstalledAsync().ConfigureAwait(false);
        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        harness.Install.WriteGameFile("dinput8.dll", "MZ not ours"u8.ToArray());

        await PressAsync(workflow).ConfigureAwait(false);

        AssertPhase(workflow, LauncherPhase.BlockedByExtraFiles);
        Assert.That(workflow.Current.ExtraFiles.Select(finding => finding.RelativePath), Is.EqualTo(new[] { "dinput8.dll" }));
        Assert.That(File.Exists(harness.Install.GamePath(FakeGame.ReportFile)), Is.False);

        await workflow.IsolateExtraFilesAsync(CancellationToken.None).ConfigureAwait(false);

        AssertPhase(workflow, LauncherPhase.Ready);
        Assert.That(File.Exists(harness.Install.GamePath("dinput8.dll")), Is.False);
        Assert.That(Directory.GetDirectories(harness.Install.Layout.QuarantineDirectory), Has.Length.EqualTo(1));
    }

    /// <summary>Deleting a planted file removes it from the quarantine too.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ADeletedFileDoesNotStayInQuarantineAsync()
    {
        await using var harness = await InstalledAsync().ConfigureAwait(false);
        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        harness.Install.WriteGameFile("dinput8.dll", "MZ not ours"u8.ToArray());
        await PressAsync(workflow).ConfigureAwait(false);

        await workflow.DeleteExtraFilesAsync(workflow.Current.ExtraFiles, CancellationToken.None).ConfigureAwait(false);

        AssertPhase(workflow, LauncherPhase.Ready);
        Assert.That(File.Exists(harness.Install.GamePath("dinput8.dll")), Is.False);
        Assert.That(Directory.GetDirectories(harness.Install.Layout.QuarantineDirectory), Is.Empty);
    }

    /// <summary>A program of the blocklist stops the game.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ABlockedProcessStopsTheGameAsync()
    {
        await using var harness = await InstalledAsync().ConfigureAwait(false);
        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        harness.Processes.Add("cheatengine-x86_64.exe");

        await PressAsync(workflow).ConfigureAwait(false);

        AssertPhase(workflow, LauncherPhase.BlockedByProcess);
        Assert.That(File.Exists(harness.Install.GamePath(FakeGame.ReportFile)), Is.False);
    }

    /// <summary>A changed manifest is refused.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AChangedManifestIsRefusedAsync()
    {
        await using var harness = await LauncherHarness.StartAsync().ConfigureAwait(false);
        var builder = harness.NewVersion("1.0.0", 20);
        harness.Publish(builder);
        harness.Cdn.Add("manifests/stable.json", builder.BuildEnvelope(TestKeys.Unknown, TestKeys.Exec));

        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);

        AssertPhase(workflow, LauncherPhase.Error);
        Assert.That(workflow.Current.Message!.Code, Is.EqualTo(LauncherErrorCode.ManifestRejected));
        Assert.That(harness.Install.SnapshotGame(), Is.Empty);
    }

    /// <summary>Without a server the version cannot be asked.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task WithoutANetworkTheVersionIsUnavailableAsync()
    {
        await using var harness = await LauncherHarness.StartAsync().ConfigureAwait(false);
        var provider = harness.Open();
        await harness.Cdn.DisposeAsync().ConfigureAwait(false);
        var workflow = provider.GetRequiredService<ILauncherWorkflow>();

        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);

        AssertPhase(workflow, LauncherPhase.Error);
        Assert.That(workflow.Current.Message!.Code, Is.EqualTo(LauncherErrorCode.ManifestUnavailable));
    }

    /// <summary>A download which was cut continues where it stopped after the launcher is opened again.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ACutDownloadContinuesAfterARestartAsync()
    {
        await using var harness = await LauncherHarness.StartAsync().ConfigureAwait(false);
        var large = RandomNumberGenerator.GetBytes(600 * 1024);
        var builder = harness.NewVersion("1.0.0", 20).AddFile("Data/large.bin", large);
        harness.Publish(builder);
        var packs = builder.BuildPacks();
        var pack = "packs/" + packs.Packs[0].Key;
        var stored = packs.Files.Single(file => file["path"]!.GetValue<string>() == "Data/large.bin")["object"]!;
        var packedSize = long.Parse(stored["packedSize"]!.ToString(), CultureInfo.InvariantCulture);
        var part = Path.Combine(harness.Install.Layout.ObjectsDirectory, stored["packedSha256"]!.GetValue<string>() + ".part");
        harness.Cdn.Inject(Fault.Throttle(200 * 1024), pack);
        var first = harness.Open();
        var workflow = first.GetRequiredService<ILauncherWorkflow>();
        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
        using var closing = new CancellationTokenSource();
        var installing = workflow.ExecutePrimaryActionAsync(closing.Token);
        using (var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30)))
        {
            while (OpenLength(part) < ReceivedBeforeClosing)
            {
                await Task.Delay(50, limit.Token).ConfigureAwait(false);
            }
        }

        // The player closes the launcher in the middle of the download.
        await closing.CancelAsync().ConfigureAwait(false);
        Assert.That(async () => await installing.ConfigureAwait(false), Throws.InstanceOf<OperationCanceledException>());
        harness.Cdn.ClearFaults();
        var before = harness.Cdn.Requests.Count;

        workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        AssertPhase(workflow, LauncherPhase.NotInstalled);
        await PressAsync(workflow).ConfigureAwait(false);

        AssertPhase(workflow, LauncherPhase.Ready);
        Assert.That(await File.ReadAllBytesAsync(harness.Install.GamePath("Data/large.bin")).ConfigureAwait(false), Is.EqualTo(large));
        var asked = harness.Cdn.Requests.Skip(before)
            .Where(request => request.Path.EndsWith(pack, StringComparison.Ordinal))
            .Sum(request => RangeLength(request.Range));
        Assert.That(asked, Is.Positive.And.LessThanOrEqualTo(packedSize - ReceivedBeforeClosing));
    }

    // The folder entry of a file which is being written keeps its old length, so the file itself is asked.
    private static long OpenLength(string path)
    {
        if (!File.Exists(path))
        {
            return 0;
        }

        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return stream.Length;
    }

    private static long RangeLength(string? range)
    {
        Assert.That(range, Does.StartWith("bytes="), "a resumed download asks for ranges");
        var bounds = range!["bytes=".Length..].Split('-');
        return long.Parse(bounds[1], CultureInfo.InvariantCulture) - long.Parse(bounds[0], CultureInfo.InvariantCulture) + 1;
    }

    private static async Task<LauncherHarness> InstalledAsync()
    {
        var harness = await LauncherHarness.StartAsync().ConfigureAwait(false);
        harness.Publish(harness.NewVersion("1.0.0", 20));
        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        await PressAsync(workflow).ConfigureAwait(false);
        AssertPhase(workflow, LauncherPhase.Ready);
        return harness;
    }

    private static Task PressAsync(ILauncherWorkflow workflow) => workflow.ExecutePrimaryActionAsync(CancellationToken.None);

    private static Task<string> ReadAsync(LauncherHarness harness, string path) => File.ReadAllTextAsync(harness.Install.GamePath(path));

    private static void AssertPhase(ILauncherWorkflow workflow, LauncherPhase phase)
        => Assert.That(workflow.Current.Phase, Is.EqualTo(phase), workflow.Current.Message?.LogDetail);
}
