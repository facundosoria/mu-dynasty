// <copyright file="CaptureTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Capture;

using System.Diagnostics;
using System.IO;
using System.Windows.Media.Imaging;
using MuDynasty.Launcher.App.DesignTime;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>"--demo --capture" writes one picture per phase and leaves with 0.</summary>
[TestFixture]
[Category("Slow")]
public class CaptureTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan FailureLimit = TimeSpan.FromSeconds(30);

    /// <summary>Every scenario becomes a picture of the right size, at both scales.</summary>
    /// <param name="scale">The scale.</param>
    /// <param name="width">The width of the pictures.</param>
    /// <param name="height">The height of the pictures.</param>
    /// <returns>The task.</returns>
    [TestCase("1.0", 960, 560)]
    [TestCase("1.5", 1440, 840)]
    public async Task CaptureWritesEveryPhaseAsync(string scale, int width, int height)
    {
        var folder = Directory.CreateTempSubdirectory("mud-capture-").FullName;
        try
        {
            var (exitCode, _) = await RunAsync(Limit, "--demo", "--capture", folder, "--scale", scale).ConfigureAwait(true);
            Assert.That(exitCode, Is.Zero, () => Failure(folder));

            var scenarios = CaptureScenarios.All();
            Assert.That(
                scenarios.Where(scenario => scenario.Panel is null).Select(scenario => scenario.Snapshot.Phase).Distinct(),
                Is.EquivalentTo(Enum.GetValues<LauncherPhase>()));
            Assert.That(
                Directory.GetFiles(folder).Select(Path.GetFileName),
                Is.EquivalentTo(scenarios.Select(scenario => scenario.Name + ".png")));
            var hashes = new Dictionary<string, string>();
            foreach (var file in Directory.GetFiles(folder))
            {
                using var stream = File.OpenRead(file);
                var picture = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                Assert.That((picture.PixelWidth, picture.PixelHeight), Is.EqualTo((width, height)), file);

                var pixels = new byte[width * height * 4];
                picture.CopyPixels(pixels, width * 4, 0);
                Assert.That(pixels.Distinct().Count(), Is.GreaterThan(64), "not a blank picture: " + file);
                hashes[Path.GetFileNameWithoutExtension(file)] = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(pixels));
            }

            Assert.That(hashes.Values, Is.Unique, "every scenario looks different");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>A folder which cannot be created ends the process with an error instead of leaving it alive.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AnImpossibleFolderEndsWithAnErrorAsync()
    {
        var file = Path.GetTempFileName();
        try
        {
            var (exitCode, error) = await RunAsync(FailureLimit, "--demo", "--capture", Path.Combine(file, "sub")).ConfigureAwait(true);

            Assert.That(exitCode, Is.EqualTo(App.CaptureFailedExitCode));
            Assert.That(error, Does.Contain("IOException").And.Contain("capture-error.txt could not be written"));
        }
        finally
        {
            File.Delete(file);
        }
    }

    /// <summary>A wrong option of the demo ends with a message and its own exit code, without a capture.</summary>
    /// <param name="option">The option.</param>
    /// <param name="value">Its value.</param>
    /// <param name="message">A part of the message.</param>
    /// <returns>The task.</returns>
    [TestCase("--scale", "NaN", "--scale must be 1.0 or 1.5.")]
    [TestCase("--scale", "0.0001", "--scale must be 1.0 or 1.5.")]
    [TestCase("--phase", "99", "Unknown phase '99'.")]
    public async Task AWrongOptionEndsWithAMessageAsync(string option, string value, string message)
    {
        var folder = Path.Combine(Path.GetTempPath(), "mud-capture-refused-" + Guid.NewGuid().ToString("N"));

        var (exitCode, error) = await RunAsync(FailureLimit, "--demo", "--capture", folder, option, value).ConfigureAwait(true);

        Assert.That(exitCode, Is.EqualTo(App.WrongArgumentsExitCode));
        Assert.That(error, Does.Contain(message));
        Assert.That(folder, Does.Not.Exist);
    }

    private static string Failure(string folder)
    {
        var report = Path.Combine(folder, "capture-error.txt");
        return File.Exists(report) ? File.ReadAllText(report) : "no error report";
    }

    private static async Task<(int ExitCode, string Error)> RunAsync(TimeSpan time, params string[] arguments)
    {
        var start = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "MuDynasty.Launcher.App.exe"))
        {
            UseShellExecute = false,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        using var limit = new CancellationTokenSource(time);
        var error = process.StandardError.ReadToEndAsync(limit.Token);
        try
        {
            await process.WaitForExitAsync(limit.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        return (process.ExitCode, await error.ConfigureAwait(true));
    }
}
