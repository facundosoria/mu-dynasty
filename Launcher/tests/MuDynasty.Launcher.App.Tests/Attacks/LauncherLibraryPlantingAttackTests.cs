// <copyright file="LauncherLibraryPlantingAttackTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Attacks;

using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using MuDynasty.Launcher.TestKit;

/// <summary>
/// A21: libraries of Windows planted next to the launcher. It publishes the launcher the way
/// <c>packaging\Pack-Launcher.ps1</c> does (self contained, as a folder), plants the libraries there, starts the demo
/// and lists what the process loaded.
/// </summary>
/// <remarks>
/// It opens the window of the launcher, so it has the category <c>Desktop</c>: exclude it with
/// <c>--filter TestCategory!=Desktop</c>. Without an interactive session it is ignored at once. It is not explicit: on
/// a developer machine it runs with all others. The first publish may need the Windows runtime packages of nuget.org.
/// </remarks>
[TestFixture]
[Category("Attack")]
[Category("Slow")]
[Category("Desktop")]
[Platform("Win")]
public class LauncherLibraryPlantingAttackTests
{
#if DEBUG
    private const string Configuration = "Debug";
#else
    private const string Configuration = "Release";
#endif

    private const string Executable = "MuDynasty.Launcher.App.exe";

    // The case of the security document: these have to come from System32.
    private static readonly string[] Required = ["version.dll", "dwmapi.dll", "d3d9.dll", "winmm.dll", "dxgi.dll"];

    // Static imports of the native libraries of WPF, which lie in the folder of the launcher, so Windows looks for
    // them there first. The search flags of the launcher do not reach them: an accepted residual risk.
    private static readonly string[] Residual = ["dwrite.dll", "uxtheme.dll", "wtsapi32.dll", "windowscodecs.dll"];

    // Further libraries which a window program may load and which Windows does not protect as "known".
    private static readonly string[] Others =
        ["userenv.dll", "profapi.dll", "cryptbase.dll", "cryptsp.dll", "textshaping.dll"];

    private string _folder = string.Empty;
    private IReadOnlyList<string> _loaded = [];
    private IReadOnlyList<string> _planted = [];

    /// <summary>Publishes the launcher, plants the libraries and starts it once for both tests.</summary>
    /// <returns>The task.</returns>
    [OneTimeSetUp]
    public async Task StartThePlantedLauncherAsync()
    {
        if (!Environment.UserInteractive)
        {
            Assert.Ignore("A21 opens the window of the launcher and needs an interactive desktop session.");
        }

        this._folder = Directory.CreateTempSubdirectory("mud-a21-").FullName;
        await PublishAsync(this._folder).ConfigureAwait(false);
        Assert.That(
            File.Exists(Path.Combine(this._folder, "coreclr.dll")), Is.True, "the publish carries the runtime");

        var planted = Required.Concat(Residual).Concat(Others)
            .Except(KnownLibraries(), StringComparer.OrdinalIgnoreCase)
            .Where(name => File.Exists(Path.Combine(Environment.SystemDirectory, name)));
        this._planted = [.. planted];
        foreach (var name in this._planted)
        {
            File.Copy(Path.Combine(Environment.SystemDirectory, name), Path.Combine(this._folder, name));
        }

        this._loaded = await ModulesOfTheStartedLauncherAsync(this._folder).ConfigureAwait(false);
    }

    /// <summary>Removes the published copy.</summary>
    [OneTimeTearDown]
    public void RemoveTheCopy()
    {
        if (this._folder.Length > 0)
        {
            Directory.Delete(this._folder, recursive: true);
        }
    }

    /// <summary>
    /// A21: none of the libraries of the security document, nor any other planted one outside the residual risk, is
    /// taken from the folder of the launcher.
    /// </summary>
    [Test]
    public void A21ALibraryNextToTheLauncherIsNotLoaded()
    {
        Assert.Multiple(() =>
        {
            Assert.That(this.LoadedNames(), Is.SupersetOf(Required).IgnoreCase, "the launcher loads these names");
            Assert.That(
                this.TakenFromTheFolder(Required.Concat(Others)),
                Is.Empty,
                "libraries taken from the folder of the launcher");
        });
    }

    /// <summary>
    /// A21, the accepted residual risk (ADR-L016): the libraries which the native parts of WPF import are still taken
    /// from the folder of the launcher. Only a process of the same user can write into the installed folder. While the
    /// risk exists it ends with a warning which names them; it fails only if any other planted library is taken from
    /// there, which would be a regression.
    /// </summary>
    [Test]
    [Category("KnownRisk")]
    public void A21AnImportOfWpfNextToTheLauncherIsNotLoaded()
    {
        var taken = this.TakenFromTheFolder(this._planted).ToList();

        Assert.That(
            taken.Except(Residual, StringComparer.OrdinalIgnoreCase),
            Is.Empty,
            "libraries taken from the folder of the launcher beyond the accepted risk");
        if (taken.Count > 0)
        {
            Assert.Warn(
                "Accepted residual risk (ADR-L016), still taken from the folder of the launcher: " + string.Join(", ", taken));
        }
    }

    // The arguments of Pack-Launcher.ps1, without the version and the packing.
    private static async Task PublishAsync(string output)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            WorkingDirectory = RepositoryPaths.LauncherRoot,
        };
        foreach (var argument in new[]
        {
            "publish", Path.Combine("src", "MuDynasty.Launcher.App", "MuDynasty.Launcher.App.csproj"),
            "-c", Configuration, "-r", "win-x64", "--self-contained", "true", "-p:PublishSingleFile=false",
            "-o", output,

            // No build server stays behind and holds files of the repository.
            "--disable-build-servers",
        })
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("dotnet did not start.");
        using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        try
        {
            var log = await process.StandardOutput.ReadToEndAsync(limit.Token).ConfigureAwait(false);
            await process.WaitForExitAsync(limit.Token).ConfigureAwait(false);
            Assert.That(process.ExitCode, Is.Zero, log);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }

    private static IEnumerable<string> KnownLibraries()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\KnownDLLs");
        return key is null ? [] : [.. key.GetValueNames().Select(name => key.GetValue(name) as string).OfType<string>()];
    }

    // Starts the demo, which uses no network and no folder of the player, and lists what it loaded.
    private static async Task<IReadOnlyList<string>> ModulesOfTheStartedLauncherAsync(string folder)
    {
        var start = new ProcessStartInfo(Path.Combine(folder, Executable))
        {
            WorkingDirectory = folder,
            UseShellExecute = false,
        };
        start.ArgumentList.Add("--demo");
        start.ArgumentList.Add("--still");
        using var process = Process.Start(start) ?? throw new InvalidOperationException("The launcher did not start.");
        try
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            while (true)
            {
                process.Refresh();
                Assert.That(process.HasExited, Is.False, "the copy of the launcher ended by itself");
                if (process.MainWindowHandle != 0)
                {
                    break;
                }

                await Task.Delay(100, limit.Token).ConfigureAwait(false);
            }

            // The window draws its first frames, which loads the graphics libraries.
            await Task.Delay(TimeSpan.FromSeconds(2), limit.Token).ConfigureAwait(false);
            process.Refresh();
            return [.. process.Modules.Cast<ProcessModule>().Select(module => module.FileName)];
        }
        finally
        {
            process.Kill();
            await process.WaitForExitAsync().ConfigureAwait(false);

            // Windows may hold the loaded files for a moment after the process ended.
            await ReleaseAsync(folder).ConfigureAwait(false);
        }
    }

    private static async Task ReleaseAsync(string folder)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        foreach (var path in Directory.GetFiles(folder))
        {
            while (File.Exists(path))
            {
                try
                {
                    File.Delete(path);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    await Task.Delay(100, limit.Token).ConfigureAwait(false);
                }
            }
        }
    }

    private IEnumerable<string?> LoadedNames() => this._loaded.Select(Path.GetFileName);

    private IEnumerable<string?> TakenFromTheFolder(IEnumerable<string> names)
        => this._loaded
            .Where(path => path.StartsWith(this._folder, StringComparison.OrdinalIgnoreCase))
            .Select(Path.GetFileName)
            .Where(name => names.Contains(name, StringComparer.OrdinalIgnoreCase));
}
