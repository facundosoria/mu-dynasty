// <copyright file="DemoTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.ViewModels;

using System.IO;
using Microsoft.Extensions.DependencyInjection;
using MuDynasty.Launcher.App.Composition;
using MuDynasty.Launcher.App.DesignTime;
using MuDynasty.Launcher.App.Tests.Composition;
using MuDynasty.Launcher.App.ViewModels;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>The demo mode: its command line and its fake engine.</summary>
[TestFixture]
public class DemoTests
{
    /// <summary>The demo walks from the start to a game which can be played.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TheDemoWalksThroughThePhasesAsync()
    {
        using var workflow = new FakeLauncherWorkflow();
        var seen = new List<LauncherPhase>();
        workflow.SnapshotChanged += (_, snapshot) =>
        {
            if (seen.LastOrDefault() != snapshot.Phase || seen.Count == 0)
            {
                seen.Add(snapshot.Phase);
            }
        };

        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(true);
        Advance(workflow, 3);
        await workflow.ExecutePrimaryActionAsync(CancellationToken.None).ConfigureAwait(true);
        Advance(workflow, 3);
        await workflow.ExecutePrimaryActionAsync(CancellationToken.None).ConfigureAwait(true);
        await workflow.ExecutePrimaryActionAsync(CancellationToken.None).ConfigureAwait(true);
        Advance(workflow, 40);
        await workflow.ExecutePrimaryActionAsync(CancellationToken.None).ConfigureAwait(true);
        Advance(workflow, 6);

        Assert.That(seen, Is.EqualTo(new[]
        {
            LauncherPhase.CheckingVersion,
            LauncherPhase.NotInstalled,
            LauncherPhase.Downloading,
            LauncherPhase.Paused,
            LauncherPhase.Downloading,
            LauncherPhase.Applying,
            LauncherPhase.VerifyingFiles,
            LauncherPhase.Ready,
            LauncherPhase.Playing,
            LauncherPhase.Ready,
        }));
    }

    /// <summary>A pinned download loops for measurements.</summary>
    [Test]
    public void APinnedDownloadStaysInItsPhase()
    {
        using var workflow = new FakeLauncherWorkflow(pinned: LauncherPhase.Downloading);

        Advance(workflow, 45);

        Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.Downloading));
    }

    /// <summary>Repairing ends with the number of repaired files.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RepairReportsTheRepairedFilesAsync()
    {
        using var workflow = new FakeLauncherWorkflow();

        await workflow.RepairAsync(CancellationToken.None).ConfigureAwait(true);
        Advance(workflow, 5);

        Assert.That(workflow.Current.RepairedFiles, Is.EqualTo(3));
    }

    /// <summary>The options of the command line.</summary>
    [Test]
    public void TheCommandLineIsRead()
    {
        var options = DemoOptions.Parse(["--demo", "--capture", "out", "--scale", "1.5", "--phase", "downloading", "--still"]);

        Assert.That(options, Is.EqualTo(new DemoOptions(true, "out", 1.5, LauncherPhase.Downloading, true)));
        Assert.That(DemoOptions.Parse([]), Is.EqualTo(new DemoOptions(false, null, 1, null, false)));
    }

    /// <summary>Wrong options are refused.</summary>
    /// <param name="line">The command line.</param>
    [TestCase("--capture out")]
    [TestCase("--demo --capture")]
    [TestCase("--demo --scale 0")]
    [TestCase("--demo --scale 1,5")]
    [TestCase("--demo --scale NaN")]
    [TestCase("--demo --scale 0.0001")]
    [TestCase("--demo --scale 2")]
    [TestCase("--demo --phase 99")]
    [TestCase("--phase Ready")]
    [TestCase("--demo --phase Dancing")]
    public void WrongOptionsAreRefused(string line)
        => Assert.That(() => DemoOptions.Parse(line.Split(' ')), Throws.ArgumentException);

    /// <summary>Wrong options of the demo become a message, not a crash.</summary>
    /// <param name="line">The command line.</param>
    [TestCase("--demo --scale NaN")]
    [TestCase("--demo --capture")]
    [TestCase("--demo --phase 99")]
    public void TheCompositionReportsWrongDemoOptions(string line)
    {
        using var folder = new TempFolder();
        using var services = Build(line, folder);

        Assert.That(services.GetRequiredService<DemoOptions>().Error, Does.Contain("--").Or.Contain("phase"));
    }

    /// <summary>Without "--demo", stray demo options do not stop the launcher.</summary>
    /// <param name="line">The command line.</param>
    [TestCase("--phase Ready")]
    [TestCase("--capture")]
    [TestCase("--scale NaN")]
    public void StrayOptionsAreIgnoredWithoutTheDemo(string line)
    {
        using var folder = new TempFolder();
        using var services = Build(line, folder);

        Assert.That(services.GetRequiredService<DemoOptions>(), Is.EqualTo(DemoOptions.None));
        Assert.That(
            Directory.Exists(Path.Combine(folder.Path, "MU Dynasty", "logs")),
            Is.True,
            "the warning is logged below the folder of the test, not below the one of the player");
    }

    /// <summary>The report of the details lists one value per line and skips missing ones.</summary>
    [Test]
    public void DetailsListTheValues()
    {
        var details = new DetailsViewModel(DemoScenarios.For(LauncherPhase.Error) with { ClientVersion = null }, TimeProvider.System);

        Assert.That(details.Lead, Does.StartWith("No se pudo descargar"));
        Assert.That(details.Report, Does.Contain("Código:    DownloadFailed").And.Not.Contain("Versión:"));
    }

    private static ServiceProvider Build(string line, TempFolder folder)
        => (ServiceProvider)AppServices.Build(line.Split(' '), TestEnvironments.Configured(false, folder.Path));

    private static void Advance(FakeLauncherWorkflow workflow, double seconds)
    {
        for (var time = TimeSpan.Zero; time < TimeSpan.FromSeconds(seconds); time += FakeLauncherWorkflow.Step)
        {
            workflow.Advance(FakeLauncherWorkflow.Step);
        }
    }
}
