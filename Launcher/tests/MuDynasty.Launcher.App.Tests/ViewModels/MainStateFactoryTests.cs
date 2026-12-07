// <copyright file="MainStateFactoryTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.ViewModels;

using MuDynasty.Launcher.App.DesignTime;
using MuDynasty.Launcher.App.ViewModels;
using MuDynasty.Launcher.Core.Apply;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>The window shows for every phase what the table of plan §7.2 says.</summary>
[TestFixture]
public class MainStateFactoryTests
{
    private const string NoBreakSpace = "\u00A0";

    // Phase, button, enabled, bar, repair link.
    private static readonly object[][] Table =
    [
        [LauncherPhase.Starting, "Iniciando…", false, BarKind.Indeterminate, false],
        [LauncherPhase.NotInstalled, "Instalar", true, BarKind.None, true],
        [LauncherPhase.CheckingVersion, "Verificando…", false, BarKind.Indeterminate, false],
        [LauncherPhase.VerifyingFiles, "Verificando archivos…", false, BarKind.Progress, false],
        [LauncherPhase.Downloading, "Pausar", true, BarKind.Progress, false],
        [LauncherPhase.Paused, "Reanudar", true, BarKind.Paused, true],
        [LauncherPhase.Applying, "Aplicando…", false, BarKind.Indeterminate, false],
        [LauncherPhase.UpdateAvailable, "Actualizar", true, BarKind.None, true],
        [LauncherPhase.Ready, "Jugar", true, BarKind.Full, true],
        [LauncherPhase.Playing, "En juego", false, BarKind.None, false],
        [LauncherPhase.BlockedByExtraFiles, "Revisar", true, BarKind.None, true],
        [LauncherPhase.BlockedByProcess, "Revisar", true, BarKind.None, true],
        [LauncherPhase.LauncherOutdated, "Actualizar launcher", true, BarKind.None, false],
        [LauncherPhase.Error, "Reintentar", true, BarKind.None, true],
    ];

    /// <summary>The table names every phase of the contract.</summary>
    [Test]
    public void TheTableCoversEveryPhase()
        => Assert.That(Table.Select(row => (LauncherPhase)row[0]), Is.EquivalentTo(Enum.GetValues<LauncherPhase>()));

    /// <summary>Button, bar and repair link of each phase.</summary>
    /// <param name="phase">The phase.</param>
    /// <param name="button">The label.</param>
    /// <param name="enabled">Whether the button can be used.</param>
    /// <param name="bar">The bar.</param>
    /// <param name="repair">Whether repair can be used.</param>
    [TestCaseSource(nameof(Table))]
    public void EachPhaseShowsItsButtonAndBar(LauncherPhase phase, string button, bool enabled, BarKind bar, bool repair)
    {
        var state = MainStateFactory.Create(DemoScenarios.For(phase));

        Assert.Multiple(() =>
        {
            Assert.That(state.ButtonText, Is.EqualTo(button));
            Assert.That(state.ButtonEnabled, Is.EqualTo(enabled));
            Assert.That(state.Bar, Is.EqualTo(bar));
            Assert.That(state.RepairEnabled, Is.EqualTo(repair));
            Assert.That(state.ProgressText ?? state.Message, Is.Not.Null.And.Not.Empty);
            Assert.That(state.ProgressText is null, Is.Not.EqualTo(state.Message is null), "text and message exclude each other");
        });
    }

    /// <summary>The demo follows the action table of architecture §3.8.</summary>
    /// <param name="phase">The phase.</param>
    /// <param name="action">The action.</param>
    [TestCase(LauncherPhase.Starting, PrimaryAction.None)]
    [TestCase(LauncherPhase.NotInstalled, PrimaryAction.Install)]
    [TestCase(LauncherPhase.CheckingVersion, PrimaryAction.None)]
    [TestCase(LauncherPhase.VerifyingFiles, PrimaryAction.None)]
    [TestCase(LauncherPhase.Downloading, PrimaryAction.Pause)]
    [TestCase(LauncherPhase.Paused, PrimaryAction.Resume)]
    [TestCase(LauncherPhase.Applying, PrimaryAction.None)]
    [TestCase(LauncherPhase.UpdateAvailable, PrimaryAction.Update)]
    [TestCase(LauncherPhase.Ready, PrimaryAction.Play)]
    [TestCase(LauncherPhase.Playing, PrimaryAction.None)]
    [TestCase(LauncherPhase.BlockedByExtraFiles, PrimaryAction.Review)]
    [TestCase(LauncherPhase.BlockedByProcess, PrimaryAction.Review)]
    [TestCase(LauncherPhase.LauncherOutdated, PrimaryAction.UpdateLauncher)]
    [TestCase(LauncherPhase.Error, PrimaryAction.Retry)]
    public void TheDemoUsesTheActionOfThePhase(LauncherPhase phase, PrimaryAction action)
    {
        var snapshot = DemoScenarios.For(phase);

        Assert.That(snapshot.Action, Is.EqualTo(action));
        Assert.That(snapshot.ActionEnabled, Is.EqualTo(action != PrimaryAction.None));
    }

    /// <summary>The download line shows files, speed and time with Spanish numbers.</summary>
    [Test]
    public void DownloadingShowsTheProgressInSpanish()
    {
        var snapshot = DemoScenarios.For(LauncherPhase.Downloading) with
        {
            Transfer = new(620, 1000, 214, 1380, 12.4 * 1024 * 1024, TimeSpan.FromSeconds(55)),
        };

        var state = MainStateFactory.Create(snapshot);

        Assert.That(state.ProgressText, Is.EqualTo($"Actualizando 1.0.3 · 214 de 1{NoBreakSpace}380 archivos · 12,4 MB/s · 55 s"));
        Assert.That(state.PercentText, Is.EqualTo("62 %"));
        Assert.That(state.BarValue, Is.EqualTo(0.62).Within(0.0001));
    }

    /// <summary>A paused download shows what is left.</summary>
    [Test]
    public void PausedShowsTheRemainingSize()
    {
        var snapshot = DemoScenarios.For(LauncherPhase.Paused) with
        {
            Transfer = new(0, 268L * 1024 * 1024, 0, 3, 0, null),
        };

        Assert.That(MainStateFactory.Create(snapshot).ProgressText, Is.EqualTo("En pausa · 0 de 3 archivos · faltan 268 MB"));
    }

    /// <summary>Applying shows what it does, how far it is and a bar.</summary>
    /// <param name="activity">The activity.</param>
    /// <param name="expected">The line.</param>
    [TestCase(ApplyActivity.Verifying, "Verificando la descarga · 4\u00A0000 de 16\u00A0000 archivos")]
    [TestCase(ApplyActivity.Installing, "Instalando · 4\u00A0000 de 16\u00A0000 archivos. No cierres el launcher.")]
    public void ApplyingShowsTheProgress(ApplyActivity activity, string expected)
    {
        var state = MainStateFactory.Create(
            DemoScenarios.For(LauncherPhase.Applying) with { Apply = new ApplyProgress(activity, 4000, 16000) });

        Assert.Multiple(() =>
        {
            Assert.That(state.ProgressText, Is.EqualTo(expected));
            Assert.That(state.Bar, Is.EqualTo(BarKind.Progress));
            Assert.That(state.BarValue, Is.EqualTo(0.25).Within(0.0001));
            Assert.That(state.PercentText, Is.EqualTo("25 %"));
            Assert.That(state.ButtonEnabled, Is.False);
        });
    }

    /// <summary>Applying without numbers, as during an update of the launcher, is indeterminate.</summary>
    [Test]
    public void ApplyingWithoutNumbersIsIndeterminate()
    {
        var state = MainStateFactory.Create(DemoScenarios.For(LauncherPhase.Applying));

        Assert.That(state.Bar, Is.EqualTo(BarKind.Indeterminate));
        Assert.That(state.ProgressText, Is.EqualTo("Instalando los archivos. No cierres el launcher."));
        Assert.That(state.PercentText, Is.Null);
    }

    /// <summary>Verifying without numbers is indeterminate.</summary>
    [Test]
    public void VerifyingWithoutNumbersIsIndeterminate()
    {
        var state = MainStateFactory.Create(DemoScenarios.For(LauncherPhase.VerifyingFiles) with { Scan = null });

        Assert.That(state.Bar, Is.EqualTo(BarKind.Indeterminate));
        Assert.That(state.PercentText, Is.Null);
    }

    /// <summary>The install button shows the size and the versions say "not installed".</summary>
    [Test]
    public void InstallShowsTheSize()
    {
        var state = MainStateFactory.Create(DemoScenarios.For(LauncherPhase.NotInstalled));

        Assert.That(state.ButtonSubText, Is.EqualTo("700 MB"));
        Assert.That(state.VersionsText, Is.EqualTo("Cliente sin instalar · Launcher 1.0.0"));
    }

    /// <summary>Repairs are announced, in singular and plural.</summary>
    /// <param name="repaired">The repaired files.</param>
    /// <param name="expected">The line.</param>
    [TestCase(0, "Todo al día · versión 1.0.3")]
    [TestCase(1, "Se reparó 1 archivo · versión 1.0.3")]
    [TestCase(3, "Se repararon 3 archivos · versión 1.0.3")]
    public void ReadyTellsAboutRepairs(int repaired, string expected)
    {
        var state = MainStateFactory.Create(DemoScenarios.For(LauncherPhase.Ready) with { RepairedFiles = repaired });

        Assert.That(state.ProgressText, Is.EqualTo(expected));
    }

    /// <summary>In maintenance the game can still be started, with a warning.</summary>
    /// <param name="availability">The server state.</param>
    /// <param name="text">The server text.</param>
    [TestCase(ServerAvailability.Maintenance, "Mantenimiento")]
    [TestCase(ServerAvailability.Offline, "Fuera de línea")]
    public void ServerProblemsWarnButAllowPlaying(ServerAvailability availability, string text)
    {
        var state = MainStateFactory.Create(
            DemoScenarios.For(LauncherPhase.Ready) with { Server = new ServerStatus(availability, null) });

        Assert.That(state.ButtonEnabled, Is.True);
        Assert.That(state.ServerText, Is.EqualTo(text));
        Assert.That(state.PlayersText, Is.Null);
        Assert.That(state.Message, Does.Contain("podés abrir el juego"));
    }

    /// <summary>The player count is shown only when it is known.</summary>
    /// <param name="players">The count.</param>
    /// <param name="expected">The text.</param>
    [TestCase(132, " · 132 jugadores")]
    [TestCase(1, " · 1 jugador")]
    [TestCase(null, null)]
    public void PlayersAreShownWhenKnown(int? players, string? expected)
    {
        var state = MainStateFactory.Create(
            DemoScenarios.For(LauncherPhase.Ready) with { Server = new ServerStatus(ServerAvailability.Online, players) });

        Assert.That(state.PlayersText, Is.EqualTo(expected));
    }

    /// <summary>Files to fetch for the installed version are a repair; another version is an update.</summary>
    /// <param name="installed">The installed version.</param>
    /// <param name="published">The published version.</param>
    /// <param name="expected">The text.</param>
    [TestCase("1.1.0", "1.1.0", "Hay archivos para reparar · versión 1.1.0")]
    [TestCase("1.0.2", "1.1.0", "Hay una actualización disponible · tenés la 1.0.2")]
    [TestCase("1.1.0", null, "Hay una actualización disponible · tenés la 1.1.0")]
    [TestCase(null, "1.1.0", "Hay una actualización disponible")]
    public void TheSameVersionWithMissingFilesIsARepair(string? installed, string? published, string expected)
    {
        var state = MainStateFactory.Create(DemoScenarios.For(LauncherPhase.UpdateAvailable) with
        {
            ClientVersion = installed,
            Message = published is null ? null : new LauncherMessage(LauncherErrorCode.None, published, null),
        });

        Assert.That(state.ProgressText, Is.EqualTo(expected));
        Assert.That(state.ButtonText, Is.EqualTo("Actualizar"));
    }

    /// <summary>Only blocking files are counted.</summary>
    [Test]
    public void BlockedByFilesCountsTheBlockingOnes()
    {
        var many = MainStateFactory.Create(DemoScenarios.For(LauncherPhase.BlockedByExtraFiles));
        var one = MainStateFactory.Create(DemoScenarios.For(LauncherPhase.BlockedByExtraFiles) with
        {
            ExtraFiles = [new ExtraFileFinding("a.dll", ExtraFileAction.Quarantine, ExtraFileReason.BlockedPattern)],
        });

        Assert.That(many.Message, Does.StartWith("Hay 3 archivos"));
        Assert.That(one.Message, Does.StartWith("Hay 1 archivo que"));
    }

    /// <summary>A blocked program is named.</summary>
    [Test]
    public void BlockedByProcessNamesTheProgram()
        => Assert.That(
            MainStateFactory.Create(DemoScenarios.For(LauncherPhase.BlockedByProcess)).Message,
            Is.EqualTo("Cerrá cheatengine-x86_64.exe para poder jugar."));

    /// <summary>Every error code has its own text and offers the details.</summary>
    [Test]
    public void EveryErrorHasAText()
    {
        var codes = Enum.GetValues<LauncherErrorCode>().Where(code => code != LauncherErrorCode.None).ToList();

        Assert.That(codes.Select(ErrorTexts.For), Is.Unique);
        Assert.That(MainStateFactory.Create(DemoScenarios.For(LauncherPhase.Error)).HasDetails, Is.True);
    }

    /// <summary>A disabled action keeps the button disabled even with a known action.</summary>
    [Test]
    public void ADisabledActionDisablesTheButton()
        => Assert.That(
            MainStateFactory.Create(DemoScenarios.For(LauncherPhase.Ready) with { ActionEnabled = false }).ButtonEnabled,
            Is.False);

    /// <summary>An error which offers no action still names the button after the error.</summary>
    [Test]
    public void AnErrorWithoutActionKeepsADisabledRetry()
    {
        var state = MainStateFactory.Create(new UnavailableLauncherWorkflow().Current);

        Assert.That(state.ButtonText, Is.EqualTo("Reintentar"));
        Assert.That(state.ButtonEnabled, Is.False);
    }

    /// <summary>Sizes, speeds and times use Spanish formats.</summary>
    [Test]
    public void NumbersAreSpanish()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SpanishFormat.Count(16004), Is.EqualTo($"16{NoBreakSpace}004"));
            Assert.That(SpanishFormat.Size(700L * 1024 * 1024), Is.EqualTo("700 MB"));
            Assert.That(SpanishFormat.Size((long)(1.9 * 1024 * 1024 * 1024)), Is.EqualTo("1,9 GB"));
            Assert.That(SpanishFormat.Size(512 * 1024), Is.EqualTo("512 KB"));
            Assert.That(SpanishFormat.Speed(12.4 * 1024 * 1024), Is.EqualTo("12,4 MB/s"));
            Assert.That(SpanishFormat.Speed(300 * 1024), Is.EqualTo("300 KB/s"));
            Assert.That(SpanishFormat.Duration(TimeSpan.Zero), Is.EqualTo("1 s"));
            Assert.That(SpanishFormat.Duration(TimeSpan.FromSeconds(60)), Is.EqualTo("1 min"));
            Assert.That(SpanishFormat.Duration(TimeSpan.FromMinutes(80)), Is.EqualTo("1 h 20 min"));
        });
    }
}
