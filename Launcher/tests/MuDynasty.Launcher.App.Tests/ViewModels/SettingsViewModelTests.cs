// <copyright file="SettingsViewModelTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.ViewModels;

using System.IO;
using Moq;
using MuDynasty.Launcher.App.DesignTime;
using MuDynasty.Launcher.App.ViewModels;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>The settings read and write the game and the launcher.</summary>
[TestFixture]
public class SettingsViewModelTests
{
    /// <summary>Saving writes the game configuration, the launcher settings and the speed limit.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SaveWritesEverythingAsync()
    {
        using var workflow = new FakeLauncherWorkflow(pinned: LauncherPhase.Ready);
        var config = new FakeGameConfigStore();
        var store = new FakeLauncherSettingsStore();
        var viewModel = new SettingsViewModel(workflow, config, store);
        await viewModel.LoadAsync().ConfigureAwait(true);
        Assert.That(viewModel.GameAvailable, Is.True);
        Assert.That(viewModel.SoundText, Is.EqualTo("80 %"));
        var saved = false;
        viewModel.Saved += (_, _) => saved = true;

        viewModel.Resolution = viewModel.Resolutions[0];
        viewModel.FullScreen = true;
        viewModel.Language = viewModel.Languages[1];
        viewModel.MusicVolume = 3;
        viewModel.SpeedLimit = viewModel.SpeedLimits[2];
        viewModel.AnimationsEnabled = false;
        await viewModel.SaveCommand.ExecuteAsync(null).ConfigureAwait(true);

        Assert.That(config.Settings, Is.EqualTo(new GameSettings(1280, 720, false, "Eng", 8, 3)));
        Assert.That(config.Server, Is.EqualTo(workflow.Current.GameServer));
        Assert.That(store.Read(), Is.EqualTo(new LauncherSettings(5 * 1024 * 1024, false)));
        Assert.That(workflow.BandwidthLimit, Is.EqualTo(5 * 1024 * 1024));
        Assert.That(saved, Is.True);
    }

    /// <summary>Without a verified manifest the game settings are neither read nor written.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task WithoutAClientOnlyTheLauncherIsSavedAsync()
    {
        using var workflow = new FakeLauncherWorkflow(pinned: LauncherPhase.NotInstalled);
        var config = new Mock<IGameConfigStore>(MockBehavior.Strict);
        var viewModel = new SettingsViewModel(workflow, config.Object, new FakeLauncherSettingsStore());

        await viewModel.LoadAsync().ConfigureAwait(true);
        await viewModel.SaveCommand.ExecuteAsync(null).ConfigureAwait(true);

        Assert.That(viewModel.GameAvailable, Is.False);
        Assert.That(viewModel.Hint, Does.Contain("instalado"));
    }

    /// <summary>Values which the lists do not offer are kept.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UnlistedValuesAreKeptAsync()
    {
        using var workflow = new FakeLauncherWorkflow(pinned: LauncherPhase.Ready);
        var config = Config(new GameSettings(3440, 1440, true, "Pol", 4, 4));
        var viewModel = new SettingsViewModel(workflow, config.Object, new FakeLauncherSettingsStore());

        await viewModel.LoadAsync().ConfigureAwait(true);
        await viewModel.SaveCommand.ExecuteAsync(null).ConfigureAwait(true);

        config.Verify(c => c.WriteAsync(
            It.IsAny<ClientInfo>(),
            new GameSettings(3440, 1440, true, "Pol", 4, 4),
            It.IsAny<ServerEndpoint>(),
            It.IsAny<CancellationToken>()));
    }

    /// <summary>A file which cannot be written keeps the panel open with an explanation.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AFailedWriteIsReportedAsync()
    {
        using var workflow = new FakeLauncherWorkflow(pinned: LauncherPhase.Ready);
        var config = Config(new GameSettings(1920, 1080, true, "Spn", 5, 5));
        config.Setup(c => c.WriteAsync(It.IsAny<ClientInfo>(), It.IsAny<GameSettings>(), It.IsAny<ServerEndpoint>(), It.IsAny<CancellationToken>()))
            .Throws(new UnauthorizedAccessException());
        var viewModel = new SettingsViewModel(workflow, config.Object, new FakeLauncherSettingsStore());
        var saved = false;
        viewModel.Saved += (_, _) => saved = true;
        await viewModel.LoadAsync().ConfigureAwait(true);

        await viewModel.SaveCommand.ExecuteAsync(null).ConfigureAwait(true);

        Assert.That(saved, Is.False);
        Assert.That(viewModel.Error, Does.StartWith("No se pudieron guardar"));
    }

    /// <summary>A configuration which cannot be read shows the panel with a message and is never overwritten.</summary>
    /// <param name="failure">The exception of the store.</param>
    /// <returns>The task.</returns>
    [TestCase(typeof(InvalidDataException))]
    [TestCase(typeof(FormatException))]
    [TestCase(typeof(IOException))]
    public async Task ABrokenConfigurationIsReportedAsync(Type failure)
    {
        using var workflow = new FakeLauncherWorkflow(pinned: LauncherPhase.Ready);
        var config = new Mock<IGameConfigStore>(MockBehavior.Strict);
        config.Setup(c => c.ReadAsync(It.IsAny<ClientInfo>(), It.IsAny<CancellationToken>()))
            .Throws((Exception)Activator.CreateInstance(failure)!);
        var viewModel = new SettingsViewModel(workflow, config.Object, new FakeLauncherSettingsStore());

        await viewModel.LoadAsync().ConfigureAwait(true);
        await viewModel.SaveCommand.ExecuteAsync(null).ConfigureAwait(true);

        Assert.That(viewModel.GameAvailable, Is.False);
        Assert.That(viewModel.SoundText, Is.EqualTo("0 %"));
    }

    /// <summary>The failed read is told to the player.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AFailedReadShowsItsMessageAsync()
    {
        using var workflow = new FakeLauncherWorkflow(pinned: LauncherPhase.Ready);
        var config = new Mock<IGameConfigStore>();
        config.Setup(c => c.ReadAsync(It.IsAny<ClientInfo>(), It.IsAny<CancellationToken>()))
            .Throws(new FormatException());
        var viewModel = new SettingsViewModel(workflow, config.Object, new FakeLauncherSettingsStore());

        await viewModel.LoadAsync().ConfigureAwait(true);

        Assert.That(viewModel.Error, Is.EqualTo("No se pudieron leer los ajustes del juego."));
    }

    private static Mock<IGameConfigStore> Config(GameSettings settings)
    {
        var config = new Mock<IGameConfigStore>();
        config.Setup(c => c.ReadAsync(It.IsAny<ClientInfo>(), It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromResult(settings));
        return config;
    }
}
