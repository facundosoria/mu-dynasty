// <copyright file="FakeGame.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Launch;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.TestKit;

/// <summary>The built files of <c>tests/TestAssets/FakeGame</c>, published as the game client.</summary>
internal static class FakeGame
{
    /// <summary>The file which steers the fake game.</summary>
    public const string ControlFile = "fakegame.control.log";

    /// <summary>The file which the fake game writes.</summary>
    public const string ReportFile = "fakegame.report.log";

    /// <summary>Gets the files of the game with their names in the game folder; the program is <c>Main.exe</c>.</summary>
    /// <returns>The names, contents and kinds.</returns>
    public static IReadOnlyList<(string Path, byte[] Content, FileKind Kind)> Files()
    {
        // The output of the fake game has the configuration and framework of these tests.
        var output = new DirectoryInfo(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory));
        var folder = Path.Combine(
            RepositoryPaths.LauncherRoot,
            "tests",
            "TestAssets",
            "FakeGame",
            "bin",
            output.Parent!.Name,
            output.Name);
        (string Path, byte[] Content, FileKind Kind) Read(string name, string source, FileKind kind)
            => (name, File.ReadAllBytes(Path.Combine(folder, source)), kind);
        return
        [
            Read("Main.exe", "FakeGame.exe", FileKind.Executable),
            Read("FakeGame.dll", "FakeGame.dll", FileKind.Executable),
            Read("FakeGame.runtimeconfig.json", "FakeGame.runtimeconfig.json", FileKind.Data),
        ];
    }

    /// <summary>Puts the fake game into a manifest, instead of its files.</summary>
    /// <param name="builder">The manifest.</param>
    /// <returns>The same builder.</returns>
    public static ManifestBuilder AddFakeGame(this ManifestBuilder builder)
    {
        builder.ClearFiles();
        foreach (var (path, content, kind) in Files())
        {
            builder.AddFile(path, content, kind);
        }

        return builder;
    }

    /// <summary>Writes the control file of the next start.</summary>
    /// <param name="gameDirectory">The game folder.</param>
    /// <param name="exitCode">The exit code.</param>
    /// <param name="waitMilliseconds">How long it runs.</param>
    public static void Control(string gameDirectory, int exitCode = 0, int waitMilliseconds = 0)
        => File.WriteAllLines(Path.Combine(gameDirectory, ControlFile), [$"exit={exitCode}", $"wait={waitMilliseconds}"]);

    /// <summary>
    /// Removes the programs of an ended game. Windows may hold them for a moment after the process ended, which
    /// would break the removal of the temporary folder.
    /// </summary>
    /// <param name="gameDirectory">The game folder.</param>
    /// <returns>The task.</returns>
    public static async Task RemoveAsync(string gameDirectory)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        foreach (var path in Directory.GetFiles(gameDirectory))
        {
            while (File.Exists(path))
            {
                try
                {
                    File.Delete(path);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    await Task.Delay(50, limit.Token).ConfigureAwait(false);
                }
            }
        }
    }

    /// <summary>Waits for the report of a started game.</summary>
    /// <param name="gameDirectory">The game folder.</param>
    /// <returns>The lines.</returns>
    public static async Task<string[]> ReportAsync(string gameDirectory)
    {
        var path = Path.Combine(gameDirectory, ReportFile);
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        while (!File.Exists(path))
        {
            await Task.Delay(20, limit.Token).ConfigureAwait(false);
        }

        return await File.ReadAllLinesAsync(path, limit.Token).ConfigureAwait(false);
    }
}
