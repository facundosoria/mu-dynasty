// <copyright file="ReviewViewModelTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.ViewModels;

using System.IO;
using Moq;
using MuDynasty.Launcher.App.DesignTime;
using MuDynasty.Launcher.App.ViewModels;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>The review panel never deletes without a confirmation.</summary>
[TestFixture]
public class ReviewViewModelTests
{
    /// <summary>Blocking files can be deleted, warnings cannot.</summary>
    [Test]
    public void OnlyBlockingFilesCanBeDeleted()
    {
        using var viewModel = Create(Mock(LauncherPhase.BlockedByExtraFiles).Object);

        Assert.That(viewModel.Items.Count(item => item.CanDelete), Is.EqualTo(3));
        Assert.That(viewModel.Items[^1].IsWarning, Is.True);
        Assert.That(viewModel.Items[1].Title, Is.EqualTo(@"game\plugins\speed.asi"));
        Assert.That(viewModel.RecheckCommand.CanExecute(null), Is.False);
    }

    /// <summary>Asking to delete only opens the question.</summary>
    [Test]
    public void DeleteAsksFirstAndCancelKeepsTheFile()
    {
        var workflow = Mock(LauncherPhase.BlockedByExtraFiles);
        using var viewModel = Create(workflow.Object);

        viewModel.DeleteCommand.Execute(viewModel.Items[0]);

        Assert.That(viewModel.IsConfirming, Is.True);
        Assert.That(viewModel.ConfirmText, Does.Contain(@"game\dinput8.dll"));
        viewModel.CancelDeleteCommand.Execute(null);
        Assert.That(viewModel.IsConfirming, Is.False);
        workflow.Verify(
            w => w.DeleteExtraFilesAsync(It.IsAny<IReadOnlyList<ExtraFileFinding>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>Confirming deletes exactly the chosen file.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ConfirmDeletesTheChosenFileAsync()
    {
        var workflow = Mock(LauncherPhase.BlockedByExtraFiles);
        using var viewModel = Create(workflow.Object);
        viewModel.DeleteCommand.Execute(viewModel.Items[0]);

        await viewModel.ConfirmDeleteCommand.ExecuteAsync(null).ConfigureAwait(true);

        workflow.Verify(w => w.DeleteExtraFilesAsync(
            It.Is<IReadOnlyList<ExtraFileFinding>>(list => list.Count == 1 && list[0].RelativePath == "dinput8.dll"),
            It.IsAny<CancellationToken>()));
        Assert.That(viewModel.IsConfirming, Is.False);
    }

    /// <summary>"Delete all" leaves the warnings alone.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DeleteAllDeletesEveryBlockingFileAsync()
    {
        using var workflow = new FakeLauncherWorkflow(pinned: LauncherPhase.BlockedByExtraFiles);
        using var viewModel = Create(workflow);

        viewModel.DeleteAllCommand.Execute(null);
        Assert.That(viewModel.ConfirmText, Does.Contain("3 archivos"));
        await viewModel.ConfirmDeleteCommand.ExecuteAsync(null).ConfigureAwait(true);

        Assert.That(viewModel.Items.Select(item => item.Title), Is.EqualTo(new[] { @"game\notas.txt" }));
        Assert.That(viewModel.IsEmpty, Is.True);
        Assert.That(viewModel.RecheckCommand.CanExecute(null), Is.True);
        Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.Ready));
    }

    /// <summary>A failed deletion is reported.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AFailedDeletionIsReportedAsync()
    {
        var workflow = Mock(LauncherPhase.BlockedByExtraFiles);
        workflow.Setup(w => w.DeleteExtraFilesAsync(It.IsAny<IReadOnlyList<ExtraFileFinding>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException());
        using var viewModel = Create(workflow.Object);
        viewModel.DeleteAllCommand.Execute(null);

        await viewModel.ConfirmDeleteCommand.ExecuteAsync(null).ConfigureAwait(true);

        Assert.That(viewModel.Error, Does.StartWith("No se pudo eliminar"));
        Assert.That(viewModel.DeleteAllCommand.CanExecute(null), Is.True);
    }

    /// <summary>With only programs, the player closes them and checks again.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ProcessesCanBeCheckedAgainAsync()
    {
        var workflow = Mock(LauncherPhase.BlockedByProcess);
        using var viewModel = Create(workflow.Object);

        Assert.That(viewModel.Title, Is.EqualTo("Revisar programas abiertos"));
        Assert.That(viewModel.Items.Single().CanDelete, Is.False);
        await viewModel.RecheckCommand.ExecuteAsync(null).ConfigureAwait(true);

        workflow.Verify(w => w.RepairAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>A folder which distinguishes case has no delete button and explains the repair.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task CaseSensitiveFoldersAreRepairedByThePlayerAsync()
    {
        var workflow = WithFiles(DemoScenarios.CaseSensitiveFiles);
        using var viewModel = Create(workflow.Object);

        Assert.That(viewModel.Items, Has.Count.EqualTo(3));
        Assert.That(viewModel.Items, Has.All.Property(nameof(ReviewItem.CanDelete)).False);
        Assert.That(viewModel.DeleteAllCommand.CanExecute(null), Is.False);
        Assert.That(viewModel.DeleteCommand.CanExecute(viewModel.Items[0]), Is.False);
        Assert.That(viewModel.IsEmpty, Is.False);
        foreach (var item in viewModel.Items)
        {
            // The marked folder and both twins point at the same folder.
            Assert.That(item.Why, Does.Contain(@"fsutil file setCaseSensitiveInfo ""game\Data\Local"" disable"));
            Assert.That(item.Why, Does.Contain("Borrá a mano").And.Contain("más profunda"));
        }

        await viewModel.RecheckCommand.ExecuteAsync(null).ConfigureAwait(true);

        workflow.Verify(w => w.RepairAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>The game folder itself, and twins which lie directly in it, name the game folder.</summary>
    /// <param name="path">The path of the finding.</param>
    /// <param name="partner">The path of its twin, if any.</param>
    [TestCase(".", null)]
    [TestCase("main.exe", "Main.exe")]
    public void TheGameFolderCanBeTheOneToRepair(string path, string? partner)
    {
        var findings = new List<ExtraFileFinding> { Case(path) };
        if (partner is not null)
        {
            findings.Add(Case(partner));
        }

        using var viewModel = Create(WithFiles(findings).Object);

        Assert.That(viewModel.Items[0].Why, Does.Contain(@"setCaseSensitiveInfo ""game"" disable"));
    }

    /// <summary>Deleting everything leaves those folders out.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DeleteAllSkipsCaseSensitiveFoldersAsync()
    {
        using var workflow = new FakeLauncherWorkflow(pinned: LauncherPhase.BlockedByExtraFiles);
        workflow.Show(workflow.Current with { ExtraFiles = [.. DemoScenarios.ExtraFiles, Case("Data")] });
        using var viewModel = Create(workflow);

        viewModel.DeleteAllCommand.Execute(null);
        await viewModel.ConfirmDeleteCommand.ExecuteAsync(null).ConfigureAwait(true);

        Assert.That(workflow.Current.ExtraFiles.Select(finding => finding.RelativePath), Is.EqualTo(new[] { "notas.txt", "Data" }));
        Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.BlockedByExtraFiles));
        await workflow.IsolateExtraFilesAsync(CancellationToken.None).ConfigureAwait(true);
        Assert.That(workflow.Current.ExtraFiles.Select(finding => finding.RelativePath), Does.Contain("Data"));
    }

    /// <summary>Control and direction characters of a name never reach the screen.</summary>
    [Test]
    public void NamesFromTheDiskAreCleaned()
    {
        const string Name = "Data/a\u202Eb\nc\u2066d\u0007";
        using var viewModel = Create(WithFiles(
            [Case(Name), new ExtraFileFinding(Name + ".dll", ExtraFileAction.Block, ExtraFileReason.BlockedPattern)]).Object);

        foreach (var text in viewModel.Items.SelectMany(item => new[] { item.Title, item.Why, item.DeleteName }))
        {
            Assert.That(text.Any(c => c is '\u202E' or '\u2066' or '\n' or '\u0007'), Is.False, text);
        }

        Assert.That(viewModel.Items[0].Why, Does.Contain("game\\Data\\a\uFFFDb\uFFFDc\uFFFDd\uFFFD"));
    }

    /// <summary>Every reason of the contract has its own explanation.</summary>
    [Test]
    public void EveryReasonIsExplained()
    {
        var findings = Enum.GetValues<ExtraFileReason>()
            .Where(reason => reason is not (ExtraFileReason.Allowed or ExtraFileReason.Unknown))
            .Select(reason => new ExtraFileFinding(reason.ToString(), ExtraFileAction.Block, reason))
            .ToList();
        using var viewModel = Create(WithFiles(findings).Object);

        Assert.That(viewModel.Items.Select(item => item.Why), Is.Unique);
        Assert.That(viewModel.Items.Select(item => item.Why), Has.None.EqualTo(MuDynasty.Launcher.App.Resources.Strings.ReasonUnknown));
    }

    private static ExtraFileFinding Case(string path) =>
        new(path, ExtraFileAction.Block, ExtraFileReason.CaseSensitiveDirectory);

    private static Mock<ILauncherWorkflow> WithFiles(IReadOnlyList<ExtraFileFinding> findings)
    {
        var workflow = new Mock<ILauncherWorkflow>();
        workflow.SetupGet(w => w.Current)
            .Returns(DemoScenarios.For(LauncherPhase.BlockedByExtraFiles) with { ExtraFiles = findings });
        return workflow;
    }

    private static Mock<ILauncherWorkflow> Mock(LauncherPhase phase)
    {
        var workflow = new Mock<ILauncherWorkflow>();
        workflow.SetupGet(w => w.Current).Returns(DemoScenarios.For(phase));
        return workflow;
    }

    private static ReviewViewModel Create(ILauncherWorkflow workflow) => new(workflow, Snapshots.Immediate);
}
