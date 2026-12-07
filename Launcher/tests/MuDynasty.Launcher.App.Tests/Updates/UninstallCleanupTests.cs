// <copyright file="UninstallCleanupTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Updates;

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using Microsoft.Extensions.DependencyInjection;
using MuDynasty.Launcher.App.Composition;
using MuDynasty.Launcher.App.Tests.Composition;
using MuDynasty.Launcher.App.Updates;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.TestKit;

/// <summary>What uninstalling removes. Everything happens in temporary folders.</summary>
[TestFixture]
[SuppressMessage("Design", "CA1001", Justification = "The tear down disposes the folder.")]
public class UninstallCleanupTests
{
    private TempFolder _folder = null!;
    private string _data = null!;

    /// <summary>Fills a data folder.</summary>
    [SetUp]
    public void SetUp()
    {
        this._folder = new TempFolder();
        this._data = Path.Combine(this._folder.Path, "MU Dynasty");
        this.Write(@"MU Dynasty\game\Main.exe");
        this.Write(@"MU Dynasty\state\index.json");
        this.Write(@"MU Dynasty\cache\objects\a.part");
        this.Write(@"MU Dynasty\launcher.json");
    }

    /// <summary>Removes it.</summary>
    [TearDown]
    public void TearDown()
    {
        foreach (var file in Directory.EnumerateFiles(this._folder.Path, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        this._folder.Dispose();
    }

    /// <summary>Without a yes the folder stays.</summary>
    [Test]
    public void WithoutAYesEverythingStays()
    {
        string? asked = null;

        var removed = UninstallCleanup.Run(this._data, folder =>
        {
            asked = folder;
            return false;
        });

        Assert.Multiple(() =>
        {
            Assert.That(removed, Is.False);
            Assert.That(asked, Is.EqualTo(this._data));
            Assert.That(Directory.EnumerateFiles(this._data, "*", SearchOption.AllDirectories).Count(), Is.EqualTo(4));
        });
    }

    /// <summary>A yes removes the folder, read-only files included, and nothing beside it.</summary>
    [Test]
    public void AYesRemovesOnlyTheDataFolder()
    {
        File.SetAttributes(Path.Combine(this._data, "game", "Main.exe"), FileAttributes.ReadOnly);
        var settings = this.Write(@"MuMain\MU Dynasty\config.ini");
        var other = this.Write(@"MU Dynasty Dev\game\Main.exe");

        var removed = UninstallCleanup.Run(this._data, _ => true);

        Assert.Multiple(() =>
        {
            Assert.That(removed, Is.True);
            Assert.That(this._data, Does.Not.Exist);
            Assert.That(settings, Does.Exist);
            Assert.That(other, Does.Exist);
        });
    }

    /// <summary>A junction inside the folder goes, what it points at stays.</summary>
    [Test]
    public void AJunctionIsNeverFollowed()
    {
        var kept = this.Write(@"outside\config.ini");
        File.SetAttributes(kept, FileAttributes.ReadOnly);
        Junction(Path.Combine(this._data, "game", "link"), Path.GetDirectoryName(kept)!);

        var removed = UninstallCleanup.Run(this._data, _ => true);

        Assert.Multiple(() =>
        {
            Assert.That(removed, Is.True);
            Assert.That(kept, Does.Exist);
            Assert.That(File.GetAttributes(kept).HasFlag(FileAttributes.ReadOnly), Is.True);
        });
    }

    /// <summary>If the folder itself is a junction, only the junction goes.</summary>
    [Test]
    public void AFolderWhichIsAJunctionKeepsItsTarget()
    {
        var target = Path.Combine(this._folder.Path, "moved");
        Directory.Move(this._data, target);
        Junction(this._data, target);

        var removed = UninstallCleanup.Run(this._data, _ => true);

        Assert.Multiple(() =>
        {
            Assert.That(removed, Is.True);
            Assert.That(this._data, Does.Not.Exist);
            Assert.That(Directory.EnumerateFiles(target, "*", SearchOption.AllDirectories).Count(), Is.EqualTo(4));
        });
    }

    /// <summary>A file in use stays, the rest goes, and the uninstall goes on.</summary>
    [Test]
    public void AFileInUseDoesNotStopTheUninstall()
    {
        var used = Path.Combine(this._data, "game", "Main.exe");
        using var held = new FileStream(used, FileMode.Open, FileAccess.Read, FileShare.None);

        var removed = UninstallCleanup.Run(this._data, _ => true);

        Assert.Multiple(() =>
        {
            Assert.That(removed, Is.False);
            Assert.That(used, Does.Exist);
            Assert.That(Path.Combine(this._data, "state"), Does.Not.Exist);
            Assert.That(Path.Combine(this._data, "launcher.json"), Does.Not.Exist);
        });
    }

    /// <summary>A question which fails keeps the data.</summary>
    [Test]
    public void AFailingQuestionKeepsEverything()
    {
        var removed = UninstallCleanup.Run(this._data, _ => throw new InvalidOperationException("no desktop"));

        Assert.That(removed, Is.False);
        Assert.That(this._data, Does.Exist);
    }

    /// <summary>Without a folder there is no question.</summary>
    [Test]
    public void WithoutAFolderNothingIsAsked()
        => Assert.That(
            UninstallCleanup.Run(Path.Combine(this._folder.Path, "absent"), _ => throw new AssertionException("asked")),
            Is.False);

    /// <summary>The folder of the question is the one the launcher installs into.</summary>
    /// <param name="debugBuild">The kind of build.</param>
    [TestCase(false)]
    [TestCase(true)]
    public void TheDataFolderIsTheInstallFolderOfTheBuild(bool debugBuild)
    {
        using var folder = new TempFolder();
        var environment = TestEnvironments.Configured(debugBuild, folder.Path);
        string[] args = debugBuild
            ? ["--dev-server", "http://127.0.0.1:8080/", "--dev-key", "test:" + Convert.ToBase64String(TestKeys.Root1.ToTrustedKey().PublicKey.Span)]
            : [];

        using var services = (ServiceProvider)AppServices.Build(args, environment);

        Assert.That(
            UninstallCleanup.DataFolderOf(environment),
            Is.EqualTo(services.GetRequiredService<LauncherCoreOptions>().InstallRoot));
    }

    private static void Junction(string link, string target)
    {
        var start = new ProcessStartInfo("cmd.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
        };
        foreach (var argument in new[] { "/c", "mklink", "/J", link, target })
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            Assert.Ignore("This drive cannot create junctions.");
        }
    }

    private string Write(string relative)
    {
        var path = Path.Combine(this._folder.Path, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, relative);
        return path;
    }
}
