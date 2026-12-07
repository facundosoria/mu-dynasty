// <copyright file="PublishFilterTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Filtering;

using System.Diagnostics;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Publisher.Building;
using MuDynasty.Launcher.Publisher.Rules;
using MuDynasty.Launcher.Publisher.Tests.Support;

/// <summary>The filter, the rules file and the kinds.</summary>
[TestFixture]
public class PublishFilterTests : PublisherTestBase
{
    /// <summary>Build artifacts, the editor and local state stay out.</summary>
    [Test]
    public async Task ExcludedFilesAreNotPublishedAsync()
    {
        foreach (var path in new[]
        {
            "Main.pdb", "Main.map", "imgui.lib", "InGameTests.exe", "MuEditor/MuEditor.ini", "imgui.ini", "Data/Interface/Thumbs.db",
            "Data/Object58/thumbs.db", "Data/Logo/logo.OZJ.bak", "Data/World34/shortcut.lnk", "Data/Sound/Custom/.gitignore",
        })
        {
            this.Fixture.AddFile(path, "excluded");
        }

        var files = await this.PrepareAsync().ConfigureAwait(false);

        Assert.That(
            files.Select(file => file.Path.Value),
            Is.EqualTo(new[]
            {
                "Data/Local/Item.bmd", "Data/World1/empty.bin", "Data/World1/terrain.ozj", "MUnique.Client.Library.dll", "Main.exe",
                "config.ini.template", "fonts/font.ttf",
            }));
    }

    /// <summary>A file which no rule names stops the publication and is listed.</summary>
    [Test]
    public void UnclassifiedFilesAreListed()
    {
        this.Fixture.AddFile("notes.txt", "?");
        this.Fixture.AddFile("tools/script.ps1", "?");

        var exception = Assert.ThrowsAsync<PublisherException>(this.PrepareAsync)!;

        Assert.That(exception.Code, Is.EqualTo(ExitCode.Rejected));
        Assert.That(exception.Message, Does.Contain("notes.txt").And.Contain("tools/script.ps1").And.StartsWith("2 files"));
    }

    /// <summary>A junction could pull files from outside the version, so it is refused.</summary>
    [Test]
    public void JunctionIsRefused()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Ignore("Junctions exist on Windows.");
        }

        var outside = Directory.CreateDirectory(Path.Combine(this.Fixture.Root, "outside")).FullName;
        var link = Path.Combine(this.Fixture.Source, "Data", "link");
        using var process = Process.Start(new ProcessStartInfo("cmd.exe", ["/c", "mklink", "/J", link, outside])
        {
            RedirectStandardOutput = true,
        })!;
        process.WaitForExit();
        Assert.That(process.ExitCode, Is.Zero);

        try
        {
            var exception = Assert.ThrowsAsync<PublisherException>(this.PrepareAsync)!;
            Assert.That(exception.Message, Does.Contain("junction"));
        }
        finally
        {
            Directory.Delete(link);
        }
    }

    /// <summary>Programs are executable, the tables and terrain critical, the rest data.</summary>
    [Test]
    public async Task KindsFollowTheRulesAsync()
    {
        var expected = new Dictionary<string, FileKind>
        {
            ["Main.exe"] = FileKind.Executable,
            ["MUnique.Client.Library.dll"] = FileKind.Executable,
            ["glew32.DLL"] = FileKind.Executable,
            ["Data/Local/Item.bmd"] = FileKind.Critical,
            ["Data/Local/Eng/Text.bmd"] = FileKind.Critical,
            ["Data/Local/Eng/Minimap/map.ozt"] = FileKind.Data,
            ["Data/Item/Sword01.bmd"] = FileKind.Critical,
            ["Data/Player/player.bmd"] = FileKind.Critical,
            ["Data/World1/EncTerrain1.att"] = FileKind.Critical,
            ["Data/gate.bmd"] = FileKind.Critical,
            ["shaders/basic.spv"] = FileKind.Critical,
            ["Data/Items/Items.json"] = FileKind.Critical,
            ["Data/UI/Html/react/index.js"] = FileKind.Critical,
            ["Data/UI/Html/react/manifest.json"] = FileKind.Data,
            ["Data/World1/terrain.ozj"] = FileKind.Data,
            ["Data/Monster/Monster01.bmd"] = FileKind.Data,
        };
        foreach (var path in expected.Keys.Where(path => !File.Exists(Path.Combine(this.Fixture.Source, path))))
        {
            this.Fixture.AddFile(path, "content of " + path);
        }

        var kinds = (await this.PrepareAsync().ConfigureAwait(false)).ToDictionary(file => file.Path.Value, file => file.Kind);

        foreach (var (path, kind) in expected)
        {
            Assert.That(kinds[path], Is.EqualTo(kind), path);
        }
    }

    /// <summary>What Windows runs, installs or opens is executable, even where a rule calls it critical.</summary>
    /// <param name="extension">The extension.</param>
    [TestCase(".exe")]
    [TestCase(".com")]
    [TestCase(".bat")]
    [TestCase(".PSM1")]
    [TestCase(".msp")]
    [TestCase(".msc")]
    [TestCase(".jar")]
    [TestCase(".url")]
    [TestCase(".scf")]
    [TestCase(".appref-ms")]
    [TestCase(".application")]
    [TestCase(".reg")]
    [TestCase(".inf")]
    [TestCase(".chm")]
    public async Task ProgramsAreExecutableAsync(string extension)
    {
        string[] paths = ["Data/World1/tool" + extension, "shaders/tool" + extension];
        foreach (var path in paths)
        {
            this.Fixture.AddFile(path, "content of " + path);
        }

        var kinds = (await this.PrepareAsync().ConfigureAwait(false)).ToDictionary(file => file.Path.Value, file => file.Kind);

        Assert.That(paths.Select(path => kinds[path]), Is.All.EqualTo(FileKind.Executable));
    }

    /// <summary>A script is critical, also where no rule names it; only the end of the name counts.</summary>
    /// <param name="extension">The extension.</param>
    [TestCase(".js")]
    [TestCase(".jse")]
    [TestCase(".VBS")]
    [TestCase(".vbe")]
    [TestCase(".wsf")]
    [TestCase(".wsh")]
    [TestCase(".hta")]
    public async Task ScriptsAreCriticalAsync(string extension)
    {
        var script = "Data/World1/tool" + extension;
        var other = script + ".ozj";
        this.Fixture.AddFile(script, "a script");
        this.Fixture.AddFile(other, "no script");

        var kinds = (await this.PrepareAsync().ConfigureAwait(false)).ToDictionary(file => file.Path.Value, file => file.Kind);

        Assert.That(kinds[script], Is.EqualTo(FileKind.Critical));
        Assert.That(kinds[other], Is.EqualTo(FileKind.Data));
    }

    /// <summary>The published template names the user folder; the source stays untouched.</summary>
    [Test]
    public async Task TemplateGetsTheClientNameInMemoryAsync()
    {
        var source = Path.Combine(this.Fixture.Source, "config.ini.template");
        var before = await File.ReadAllBytesAsync(source).ConfigureAwait(false);

        var template = (await this.PrepareAsync().ConfigureAwait(false)).Single(file => file.Path.Value == "config.ini.template");

        Assert.That(
            Encoding.UTF8.GetString(await template.Source.ReadAsync(CancellationToken.None).ConfigureAwait(false)),
            Is.EqualTo("[Window]\r\nWidth=1024\r\n[Client]\r\nName=MU Dynasty\r\n"));
        Assert.That(await File.ReadAllBytesAsync(source).ConfigureAwait(false), Is.EqualTo(before));
    }

    /// <summary>A version without the entry program or the template is refused.</summary>
    /// <param name="path">The file which is missing.</param>
    [TestCase("Main.exe")]
    [TestCase("config.ini.template")]
    public void RequiredFilesMustExist(string path)
    {
        File.Delete(Path.Combine(this.Fixture.Source, path));

        Assert.That(Assert.ThrowsAsync<PublisherException>(this.PrepareAsync)!.Code, Is.EqualTo(ExitCode.Rejected));
    }

    /// <summary>A misspelled property of the rules is an error, not silently ignored.</summary>
    [Test]
    public void UnknownRuleIsAnError()
    {
        var text = File.ReadAllText(this.Fixture.RulesPath).Replace("\"critical\"", "\"critial\"", StringComparison.Ordinal);
        File.WriteAllText(this.Fixture.RulesPath, text);

        Assert.That(Assert.Throws<PublisherException>(() => PublishRules.Load(this.Fixture.RulesPath))!.Code, Is.EqualTo(ExitCode.Usage));
    }

    private Task<IReadOnlyList<PreparedFile>> PrepareAsync()
        => ClientPreparer.PrepareAsync(this.Fixture.Source, PublishRules.Load(this.Fixture.RulesPath), CancellationToken.None);
}
