// <copyright file="GameProcessDetectorTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Launch;

using System.Diagnostics;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.TestKit;

/// <summary>Processes are found by the folder of their program.</summary>
[TestFixture]
[Category("Slow")]
public class GameProcessDetectorTests
{
    /// <summary>Only a program which runs from the game folder is found.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FindsOnlyProgramsOfTheGameFolderAsync()
    {
        using var install = new TempInstall(FakeGame.Files().Select(file => (file.Path, file.Content)));
        FakeGame.Control(install.Layout.GameDirectory, waitMilliseconds: 20_000);
        var detector = new GameProcessDetector();
        Assert.That(detector.FindRunning(install.Layout.GameDirectory), Is.Empty);

        using var game = Process.Start(new ProcessStartInfo(install.GamePath("Main.exe"))
        {
            WorkingDirectory = install.Layout.GameDirectory,
        })!;
        try
        {
            await FakeGame.ReportAsync(install.Layout.GameDirectory).ConfigureAwait(false);

            Assert.That(detector.FindRunning(install.Layout.GameDirectory + Path.DirectorySeparatorChar), Is.EqualTo(new[] { game.Id }));
            Assert.That(detector.FindRunning(install.Layout.GameDirectory.ToUpperInvariant()), Is.EqualTo(new[] { game.Id }));

            // A folder whose name starts the same is another folder.
            Assert.That(detector.FindRunning(install.Layout.GameDirectory[..^1]), Is.Empty);
        }
        finally
        {
            game.Kill();
            await game.WaitForExitAsync().ConfigureAwait(false);
            await FakeGame.RemoveAsync(install.Layout.GameDirectory).ConfigureAwait(false);
        }
    }
}
