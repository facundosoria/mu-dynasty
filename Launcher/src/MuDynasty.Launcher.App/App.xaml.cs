// <copyright file="App.xaml.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App;

using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using MuDynasty.Launcher.App.DesignTime;
using MuDynasty.Launcher.App.ViewModels;
using MuDynasty.Launcher.App.Views;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>The WPF application.</summary>
public partial class App : Application
{
    /// <summary>The exit code of a failed capture.</summary>
    public const int CaptureFailedExitCode = 1;

    /// <summary>The exit code of a demo command line which cannot be read.</summary>
    public const int WrongArgumentsExitCode = 2;

    private readonly IServiceProvider _services;

    /// <summary>Initializes a new instance of the <see cref="App"/> class.</summary>
    /// <param name="services">The composed services.</param>
    public App(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);
        this._services = services;
    }

    /// <inheritdoc />
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var options = this._services.GetRequiredService<DemoOptions>();
        if (options.Error is { } error)
        {
            Console.Error.WriteLine(error);
            this.Shutdown(WrongArgumentsExitCode);
            return;
        }

        if (options.CaptureFolder is { } folder)
        {
            this.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            _ = this.CaptureAsync(folder, options.Scale);
            return;
        }

        var settings = this._services.GetRequiredService<ILauncherSettingsStore>();
        var workflow = this._services.GetRequiredService<ILauncherWorkflow>();
        var viewModel = new MainViewModel(
            workflow,
            this._services.GetRequiredService<IGameConfigStore>(),
            new DispatcherUiDispatcher(this.Dispatcher));
        var window = new MainWindow(
            viewModel,
            settings,
            this._services.GetRequiredService<LauncherLinks>(),
            this._services.GetRequiredService<TimeProvider>());
        if (workflow is FakeLauncherWorkflow demo)
        {
            window.PreviewKeyDown += (_, key) =>
            {
                if (key.Key == Key.F2)
                {
                    new PhaseSelectorWindow(demo) { Owner = window }.Show();
                }
            };
        }

        this.ShutdownMode = ShutdownMode.OnMainWindowClose;
        this.MainWindow = window;
        window.StartMotion();
        window.Show();
        _ = viewModel.StartAsync();
    }

    /// <inheritdoc />
    protected override void OnExit(ExitEventArgs e)
    {
        (this._services as IDisposable)?.Dispose();
        base.OnExit(e);
    }

    [SuppressMessage("Design", "CA1031", Justification = "The report is a help; failing to write it must not keep the process alive.")]
    private static async Task ReportCaptureFailureAsync(string folder, Exception failure)
    {
        await Console.Error.WriteLineAsync(failure.ToString()).ConfigureAwait(true);
        try
        {
            Directory.CreateDirectory(folder);
            await File.WriteAllTextAsync(Path.Combine(folder, "capture-error.txt"), failure.ToString()).ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            await Console.Error.WriteLineAsync("capture-error.txt could not be written: " + exception.Message).ConfigureAwait(true);
        }
    }

    [SuppressMessage("Design", "CA1031", Justification = "Every failure of a capture becomes an exit code and a file.")]
    private async Task CaptureAsync(string folder, double scale)
    {
        var exitCode = CaptureFailedExitCode;
        try
        {
            await CaptureRunner.RunAsync(folder, scale).ConfigureAwait(true);
            exitCode = 0;
        }
        catch (Exception exception)
        {
            await ReportCaptureFailureAsync(folder, exception).ConfigureAwait(true);
        }
        finally
        {
            this.Shutdown(exitCode);
        }
    }
}
