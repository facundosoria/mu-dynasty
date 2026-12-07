// <copyright file="Program.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App;

using MuDynasty.Launcher.App.Composition;
using MuDynasty.Launcher.App.Updates;
using Velopack;

/// <summary>The entry point of the launcher.</summary>
internal static class Program
{
    /// <summary>Starts the window.</summary>
    /// <param name="args">The command line arguments.</param>
    /// <returns>The exit code.</returns>
    [STAThread]
    public static int Main(string[] args)
    {
        // First of all, before anything else can load a library.
        _ = NativeMethods.RestrictLibrarySearch();

        // Runs the hooks of the installer and ends the process during them. Packages are never applied on their
        // own: only the self update applies one, after the signed manifest accepted it.
        VelopackApp.Build()
            .SetAutoApplyOnStartup(false)
            .OnBeforeUninstallFastCallback(_ => UninstallCleanup.Run(
                UninstallCleanup.DataFolderOf(AppEnvironment.Current),
                UninstallQuestion.Ask))
            .Run();

        var app = new App(AppServices.Build(args));
        app.InitializeComponent();
        return app.Run();
    }
}
