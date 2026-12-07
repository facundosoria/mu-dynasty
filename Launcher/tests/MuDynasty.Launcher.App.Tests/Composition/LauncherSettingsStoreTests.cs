// <copyright file="LauncherSettingsStoreTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Composition;

using System.IO;
using System.Text;
using MuDynasty.Launcher.App.Settings;
using MuDynasty.Launcher.App.ViewModels;
using MuDynasty.Launcher.Core.Manifest;

/// <summary>The file of the settings of the launcher.</summary>
[TestFixture]
public class LauncherSettingsStoreTests
{
    /// <summary>Without a file the defaults apply, and nothing is written by reading.</summary>
    [Test]
    public void WithoutAFileTheDefaultsApply()
    {
        using var folder = new TempFolder();
        var root = Path.Combine(folder.Path, "MU Dynasty");

        var store = new LauncherSettingsStore(root);

        Assert.Multiple(() =>
        {
            Assert.That(store.InstallRoot, Is.EqualTo(root));
            Assert.That(store.Channel, Is.EqualTo(ManifestChannel.Stable));
            Assert.That(store.LogsFolder, Is.EqualTo(Path.Combine(root, "logs")));
            Assert.That(store.Read(), Is.EqualTo(new LauncherSettings(null, true)));
            Assert.That(store.LoadProblem, Is.Null);
            Assert.That(Directory.Exists(root), Is.False);
        });
    }

    /// <summary>Saved settings are read back, and what this version does not know stays.</summary>
    [Test]
    public void WritingKeepsUnknownValues()
    {
        using var folder = new TempFolder();
        var file = Path.Combine(folder.Path, LauncherSettingsStore.FileName);
        File.WriteAllText(file, """{ "channel": "test", "somethingNew": 7 }""");

        new LauncherSettingsStore(folder.Path).Write(new LauncherSettings(2048, false));
        var store = new LauncherSettingsStore(folder.Path);

        Assert.Multiple(() =>
        {
            Assert.That(store.Read(), Is.EqualTo(new LauncherSettings(2048, false)));
            Assert.That(store.Channel, Is.EqualTo(ManifestChannel.Test));
            Assert.That(File.ReadAllText(file), Does.Contain("\"somethingNew\": 7"));
            Assert.That(Directory.GetFiles(folder.Path), Is.EqualTo(new[] { file }));
        });
    }

    /// <summary>A file with a byte order mark, as Windows PowerShell writes it, applies.</summary>
    /// <param name="encoding">The name of the encoding.</param>
    [TestCase("utf-8")]
    [TestCase("utf-16")]
    [TestCase("utf-16BE")]
    public void AFileWithAByteOrderMarkIsRead(string encoding)
    {
        using var folder = new TempFolder();
        var file = Path.Combine(folder.Path, LauncherSettingsStore.FileName);
        var install = Path.Combine(folder.Path, "Juegos año");
        var escaped = install.Replace(@"\", @"\\", StringComparison.Ordinal);
        var json = $$"""{ "channel": "test", "installFolder": "{{escaped}}" }""";
        File.WriteAllText(file, json, Encoding.GetEncoding(encoding));
        Assert.That(File.ReadAllBytes(file)[0], Is.AnyOf((byte)0xEF, (byte)0xFF, (byte)0xFE), "the mark was written");

        var store = new LauncherSettingsStore(folder.Path);

        Assert.Multiple(() =>
        {
            Assert.That(store.LoadProblem, Is.Null);
            Assert.That(store.Channel, Is.EqualTo(ManifestChannel.Test));
            Assert.That(store.InstallRoot, Is.EqualTo(install));
        });
    }

    /// <summary>Bytes which are not UTF-8 are reported instead of becoming another folder name.</summary>
    [Test]
    public void AFileInAnotherEncodingIsReported()
    {
        using var folder = new TempFolder();
        File.WriteAllBytes(
            Path.Combine(folder.Path, LauncherSettingsStore.FileName),
            Encoding.Latin1.GetBytes("""{ "channel": "test", "installFolder": "C:\\año" }"""));

        var store = new LauncherSettingsStore(folder.Path);

        Assert.Multiple(() =>
        {
            Assert.That(store.LoadProblem, Is.Not.Null);
            Assert.That(store.InstallRoot, Is.EqualTo(folder.Path));
        });
    }

    /// <summary>A damaged file or wrong values stand for the defaults.</summary>
    /// <param name="content">The content of the file.</param>
    /// <param name="unreadable">Whether the file as a whole cannot be read, which is reported.</param>
    [TestCase("not json", true)]
    [TestCase("[1]", true)]
    [TestCase("", true)]
    [TestCase("""{ "channel": "test", "channel": "test" }""", true)]
    [TestCase("""{ "installFolder": "relative", "channel": 1, "maxBytesPerSecond": -5, "animationsEnabled": "no" }""", false)]
    public void WrongContentStandsForTheDefaults(string content, bool unreadable)
    {
        using var folder = new TempFolder();
        File.WriteAllText(Path.Combine(folder.Path, LauncherSettingsStore.FileName), content);

        var store = new LauncherSettingsStore(folder.Path);

        Assert.Multiple(() =>
        {
            Assert.That(store.InstallRoot, Is.EqualTo(folder.Path));
            Assert.That(store.Channel, Is.EqualTo(ManifestChannel.Stable));
            Assert.That(store.Read(), Is.EqualTo(new LauncherSettings(null, true)));
            Assert.That(store.LoadProblem, unreadable ? Is.Not.Null.And.Not.Empty : Is.Null);
        });
    }

    /// <summary>The folders of the player are shown by their variables, without the name of the account.</summary>
    [Test]
    public void PathsAreShownWithoutTheAccountName()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        var store = new LauncherSettingsStore(Path.Combine(local, "MU Dynasty"));

        Assert.That(store.InstallFolder, Is.EqualTo(@"%LOCALAPPDATA%\MU Dynasty"));
    }
}
