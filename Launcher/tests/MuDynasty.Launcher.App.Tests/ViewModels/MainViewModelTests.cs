// <copyright file="MainViewModelTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.ViewModels;

using Moq;
using MuDynasty.Launcher.App.DesignTime;
using MuDynasty.Launcher.App.ViewModels;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>The view model forwards to the engine and follows its snapshots.</summary>
[TestFixture]
public class MainViewModelTests
{
    /// <summary>A new snapshot changes the state and the commands.</summary>
    [Test]
    public void SnapshotsUpdateTheState()
    {
        using var workflow = new FakeLauncherWorkflow(pinned: LauncherPhase.Ready);
        using var viewModel = Create(workflow);

        workflow.Show(DemoScenarios.For(LauncherPhase.Playing));

        Assert.That(viewModel.State.ButtonText, Is.EqualTo("En juego"));
        Assert.That(viewModel.PrimaryCommand.CanExecute(null), Is.False);
        Assert.That(viewModel.RepairCommand.CanExecute(null), Is.False);
    }

    /// <summary>The main button and the repair link call the engine.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task CommandsCallTheEngineAsync()
    {
        var workflow = Mock(LauncherPhase.Ready);
        using var viewModel = Create(workflow.Object);

        await viewModel.StartAsync().ConfigureAwait(true);
        await viewModel.PrimaryCommand.ExecuteAsync(null).ConfigureAwait(true);
        await viewModel.RepairCommand.ExecuteAsync(null).ConfigureAwait(true);

        workflow.Verify(w => w.StartAsync(It.IsAny<CancellationToken>()), Times.Once);
        workflow.Verify(w => w.ExecutePrimaryActionAsync(It.IsAny<CancellationToken>()), Times.Once);
        workflow.Verify(w => w.RepairAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>"Review" opens the panel instead of calling the engine.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ReviewOpensThePanelAsync()
    {
        var workflow = Mock(LauncherPhase.BlockedByExtraFiles);
        using var viewModel = Create(workflow.Object);
        var panels = new List<PanelKind>();
        viewModel.PanelRequested += (_, panel) => panels.Add(panel);

        await viewModel.PrimaryCommand.ExecuteAsync(null).ConfigureAwait(true);
        viewModel.OpenSettingsCommand.Execute(null);
        viewModel.OpenDetailsCommand.Execute(null);

        Assert.That(panels, Is.EqualTo(new[] { PanelKind.Review, PanelKind.Settings, PanelKind.Details }));
        workflow.Verify(w => w.ExecutePrimaryActionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>A failing engine shows an error and offers to retry.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AFailureShowsAnErrorAsync()
    {
        var workflow = Mock(LauncherPhase.Ready);
        workflow.Setup(w => w.ExecutePrimaryActionAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("secret path"));
        using var viewModel = Create(workflow.Object);

        await viewModel.PrimaryCommand.ExecuteAsync(null).ConfigureAwait(true);

        Assert.That(viewModel.State.ButtonText, Is.EqualTo("Reintentar"));
        Assert.That(viewModel.State.Message, Is.EqualTo("Algo salió mal. Reintentá."));
        var report = viewModel.CreateDetails(TimeProvider.System).Report;
        Assert.That(report, Does.Contain(nameof(InvalidOperationException)).And.Not.Contain("secret path"));
    }

    /// <summary>Pausing can run while the install action still runs.</summary>
    [Test]
    public void ThePrimaryCommandAllowsASecondPress()
    {
        var workflow = Mock(LauncherPhase.Downloading);
        var running = new TaskCompletionSource();
        workflow.Setup(w => w.ExecutePrimaryActionAsync(It.IsAny<CancellationToken>())).Returns(running.Task);
        using var viewModel = Create(workflow.Object);

        viewModel.PrimaryCommand.Execute(null);

        Assert.That(viewModel.PrimaryCommand.CanExecute(null), Is.True);
        running.SetResult();
    }

    /// <summary>A disposed view model ignores later snapshots.</summary>
    [Test]
    public void DisposeStopsListening()
    {
        using var workflow = new FakeLauncherWorkflow(pinned: LauncherPhase.Ready);
        var viewModel = Create(workflow);
        viewModel.Dispose();

        workflow.Show(DemoScenarios.For(LauncherPhase.Playing));

        Assert.That(viewModel.State.ButtonText, Is.EqualTo("Jugar"));
    }

    private static Mock<ILauncherWorkflow> Mock(LauncherPhase phase)
    {
        var workflow = new Mock<ILauncherWorkflow>();
        workflow.SetupGet(w => w.Current).Returns(DemoScenarios.For(phase));
        return workflow;
    }

    private static MainViewModel Create(ILauncherWorkflow workflow) =>
        new(workflow, Moq.Mock.Of<IGameConfigStore>(), Snapshots.Immediate);
}
