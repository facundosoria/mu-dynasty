// <copyright file="IniGameConfigStoreTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Launch;

using System.Diagnostics.CodeAnalysis;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.TestKit;

/// <summary>The configuration of the game keeps everything which the launcher does not change.</summary>
[TestFixture]
[SuppressMessage("Design", "CA1001", Justification = "The folder is removed after every test.")]
public class IniGameConfigStoreTests
{
    private const string Example = """
        ; The settings of the player.
        [Client]
        Name=MU Dynasty
        [LOGIN]
        RememberMe=1
        Language = Eng
        EncryptedPassword=0011AABB
        [Window]
        Width=1024
        Height=768
        Mode=Borderless
        TitleShowMap=1

        ; Volumes from 0 to 10.
        [Audio]
        SoundVolume=5
        MusicVolume=5
        [CONNECTION SETTINGS]
        ServerIP=localhost
        ServerPort=44405
        Relay=
        [Unknown Section]
        Strange line without a value
        key = "quoted"

        """;

    private static readonly ClientInfo Client = new(ManifestPath.Create("Main.exe"), "MU Dynasty", "30405");
    private static readonly ServerEndpoint Server = new("play.mu-dynasty.invalid", 55901);

    private TempInstall _folder = null!;

    private string ApplicationData => Path.Combine(this._folder.Root, "appdata");

    private string ConfigPath => Path.Combine(this.ApplicationData, "MuMain", "MU Dynasty", "config.ini");

    /// <summary>Creates a temporary folder.</summary>
    [SetUp]
    public void SetUp() => this._folder = new TempInstall();

    /// <summary>Removes the folder.</summary>
    [TearDown]
    public void TearDown() => this._folder.Dispose();

    /// <summary>The path is below the application data folder, in the folder which the manifest names.</summary>
    [Test]
    public void ThePathFollowsTheUserFolderOfTheClient()
    {
        using var store = this.Store();

        Assert.That(store.GetConfigPath(Client), Is.EqualTo(this.ConfigPath));
        using var real = new IniGameConfigStore();
        var applicationData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        Assert.That(real.GetConfigPath(Client), Is.EqualTo(Path.Combine(applicationData, "MuMain", "MU Dynasty", "config.ini")));
    }

    /// <summary>A user folder which is not one folder name is refused.</summary>
    /// <param name="name">The name.</param>
    [TestCase("")]
    [TestCase("..")]
    [TestCase("a/b")]
    [TestCase(@"a\b")]
    [TestCase(@"C:\Windows")]
    public void AStrangeUserFolderIsRefused(string name)
    {
        using var store = this.Store();

        Assert.That(() => store.GetConfigPath(Client with { UserFolderName = name }), Throws.ArgumentException);
    }

    /// <summary>Only the values of the launcher change; lines, comments, order, sections and line ends stay.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task WritingChangesOnlyItsValuesAsync()
    {
        var original = Example.ReplaceLineEndings("\r\n");
        await this.WriteFileAsync(Encoding.ASCII.GetBytes(original)).ConfigureAwait(false);
        using var store = this.Store();

        await store.WriteAsync(Client, new GameSettings(1920, 1080, true, "Spn", 8, 0), Server, CancellationToken.None)
            .ConfigureAwait(false);

        var expected = original
            .Replace("Language = Eng", "Language = Spn", StringComparison.Ordinal)
            .Replace("Width=1024", "Width=1920", StringComparison.Ordinal)
            .Replace("Height=768", "Height=1080", StringComparison.Ordinal)
            .Replace("Mode=Borderless", "Mode=Windowed", StringComparison.Ordinal)
            .Replace("TitleShowMap=1\r\n", "TitleShowMap=1\r\nWindowed=1\r\n", StringComparison.Ordinal)
            .Replace("SoundVolume=5", "SoundVolume=8", StringComparison.Ordinal)
            .Replace("MusicVolume=5", "MusicVolume=0", StringComparison.Ordinal)
            .Replace("ServerIP=localhost", "ServerIP=play.mu-dynasty.invalid", StringComparison.Ordinal)
            .Replace("ServerPort=44405", "ServerPort=55901", StringComparison.Ordinal);
        Assert.That(Encoding.ASCII.GetString(await File.ReadAllBytesAsync(this.ConfigPath).ConfigureAwait(false)), Is.EqualTo(expected));
        Assert.That(Directory.GetFiles(Path.GetDirectoryName(this.ConfigPath)!), Has.Length.EqualTo(1));
        Assert.That(
            await store.ReadAsync(Client, CancellationToken.None).ConfigureAwait(false),
            Is.EqualTo(new GameSettings(1920, 1080, true, "Spn", 8, 0)));
    }

    /// <summary>The window mode is written as the client reads it, and a borderless player stays borderless.</summary>
    /// <param name="before">The line of the window section.</param>
    /// <param name="windowed">What the player chose.</param>
    /// <param name="mode">The expected mode.</param>
    /// <returns>The task.</returns>
    [TestCase("Mode=Borderless", false, "Borderless")]
    [TestCase("Mode=borderless", true, "Windowed")]
    [TestCase("Mode=Windowed", false, "Fullscreen")]
    [TestCase("Windowed=0", false, "Fullscreen")]
    [TestCase("Windowed=0", true, "Windowed")]
    public async Task WritesTheWindowModeOfTheClientAsync(string before, bool windowed, string mode)
    {
        await this.WriteFileAsync(Encoding.ASCII.GetBytes($"[Window]\r\n{before}\r\n")).ConfigureAwait(false);
        using var store = this.Store();

        await store.WriteAsync(Client, new GameSettings(800, 600, windowed, "Eng", 1, 1), Server, CancellationToken.None)
            .ConfigureAwait(false);

        var lines = await File.ReadAllLinesAsync(this.ConfigPath).ConfigureAwait(false);
        Assert.That(lines, Has.Member($"Mode={mode}").And.Member(windowed ? "Windowed=1" : "Windowed=0"));
    }

    /// <summary>Mode decides over the older Windowed key; without both, the defaults of the client apply.</summary>
    /// <param name="content">The window section.</param>
    /// <param name="windowed">The expected value.</param>
    /// <returns>The task.</returns>
    [TestCase("Mode=Fullscreen\nWindowed=1", false)]
    [TestCase("Mode=Windowed\nWindowed=0", true)]
    [TestCase("Mode=Borderless", false)]
    [TestCase("Mode=Strange\nWindowed=0", false)]
    [TestCase("Windowed=0", false)]
    [TestCase("", true)]
    public async Task ReadsTheWindowModeAsTheClientDoesAsync(string content, bool windowed)
    {
        await this.WriteFileAsync(Encoding.ASCII.GetBytes("[Window]\n" + content)).ConfigureAwait(false);
        using var store = this.Store();

        Assert.That((await store.ReadAsync(Client, CancellationToken.None).ConfigureAwait(false)).Windowed, Is.EqualTo(windowed));
    }

    /// <summary>Broken values read as defaults, and volumes stay in their range.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ReadingToleratesBrokenValuesAsync()
    {
        var content = "[window]\nwidth=wide\nHEIGHT=-1\n[audio]\nSoundVolume=99\nMusicVolume=\n[LOGIN]\nLanguage=\"Por\"\n";
        await this.WriteFileAsync(Encoding.ASCII.GetBytes(content)).ConfigureAwait(false);
        using var store = this.Store();

        Assert.That(
            await store.ReadAsync(Client, CancellationToken.None).ConfigureAwait(false),
            Is.EqualTo(new GameSettings(1024, 768, true, "Por", 10, 5)));
    }

    /// <summary>A missing file and folder read as defaults and are created by writing.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task CreatesTheFileAndTheFolderAsync()
    {
        using var store = this.Store();
        var defaults = await store.ReadAsync(Client, CancellationToken.None).ConfigureAwait(false);
        Assert.That(defaults, Is.EqualTo(new GameSettings(1024, 768, true, "Eng", 5, 5)));
        Assert.That(Directory.Exists(this.ApplicationData), Is.False, "reading creates nothing");

        await store.WriteAsync(Client, defaults, Server, CancellationToken.None).ConfigureAwait(false);

        string[] expected =
        [
            "[Window]",
            "Width=1024",
            "Height=768",
            "Mode=Windowed",
            "Windowed=1",
            "[LOGIN]",
            "Language=Eng",
            "[Audio]",
            "SoundVolume=5",
            "MusicVolume=5",
            "[CONNECTION SETTINGS]",
            "ServerIP=play.mu-dynasty.invalid",
            "ServerPort=55901",
            string.Empty,
        ];
        Assert.That(
            await File.ReadAllTextAsync(this.ConfigPath).ConfigureAwait(false),
            Is.EqualTo(string.Join("\r\n", expected)));
    }

    /// <summary>A new file starts from the template of the game, which stays as it is.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ANewFileStartsFromTheTemplateAsync()
    {
        var template = Path.Combine(this._folder.Root, IniGameConfigStore.TemplateFileName);
        var content = "[Client]\r\nName=MU Dynasty\r\n[LOGIN]\r\nLanguage=Spn\r\n[UI]\r\nRmlTheme=modern";
        await File.WriteAllTextAsync(template, content).ConfigureAwait(false);
        using var store = new IniGameConfigStore(template, this.ApplicationData);

        var settings = await store.ReadAsync(Client, CancellationToken.None).ConfigureAwait(false);
        Assert.That(settings.Language, Is.EqualTo("Spn"));
        await store.WriteAsync(Client, settings, Server, CancellationToken.None).ConfigureAwait(false);

        var written = await File.ReadAllTextAsync(this.ConfigPath).ConfigureAwait(false);
        Assert.That(written, Does.StartWith("[Client]\r\nName=MU Dynasty\r\n").And.Contain("[UI]\r\nRmlTheme=modern\r\n[Window]\r\n"));
        Assert.That(await File.ReadAllTextAsync(template).ConfigureAwait(false), Is.EqualTo(content));
    }

    /// <summary>
    /// The line ends and other characters are kept; a file with a byte order mark is written without it, in single
    /// bytes.
    /// </summary>
    /// <param name="encoding">The encoding of the file.</param>
    /// <returns>The task.</returns>
    [TestCase("utf-8-bom")]
    [TestCase("utf-16")]
    [TestCase("utf-16-big")]
    [TestCase("latin1")]
    public async Task KeepsTheEncodingAsync(string encoding)
    {
        var chosen = encoding switch
        {
            "utf-8-bom" => new UTF8Encoding(true),
            "utf-16" => new UnicodeEncoding(false, true),
            "utf-16-big" => new UnicodeEncoding(true, true),
            _ => Encoding.Latin1,
        };
        var text = "; Configuración\n[LOGIN]\nLanguage=Eng\nName=señor\n";
        byte[] original = [.. chosen.GetPreamble(), .. chosen.GetBytes(text)];
        await this.WriteFileAsync(original).ConfigureAwait(false);
        using var store = this.Store();

        await store.WriteAsync(Client, new GameSettings(1024, 768, true, "Spn", 5, 5), Server, CancellationToken.None)
            .ConfigureAwait(false);

        var written = await File.ReadAllBytesAsync(this.ConfigPath).ConfigureAwait(false);
        var changed = text.Replace("=Eng", "=Spn", StringComparison.Ordinal) + "[Window]\n";

        // The bytes of UTF-8 stay as they are: only its mark goes.
        var single = encoding.StartsWith("utf-16", StringComparison.Ordinal) ? Encoding.Latin1 : chosen;
        var start = single.GetBytes(changed);
        Assert.That(written.Take(start.Length), Is.EqualTo(start));
    }

    /// <summary>A value cannot add lines to the file.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AValueWithALineBreakIsRefusedAsync()
    {
        await this.WriteFileAsync(Encoding.ASCII.GetBytes("[Window]\n")).ConfigureAwait(false);
        using var store = this.Store();

        Assert.ThrowsAsync<ArgumentException>(async () => await store
            .WriteAsync(Client, new GameSettings(1, 1, true, "Eng\r\n[Evil]", 1, 1), Server, CancellationToken.None)
            .ConfigureAwait(false));
        Assert.That(await File.ReadAllTextAsync(this.ConfigPath).ConfigureAwait(false), Is.EqualTo("[Window]\n"));
    }

    /// <summary>A file which is too large reads as the defaults, and writing keeps it as a backup.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AHugeFileReadsAsDefaultsAndIsKeptAsABackupAsync()
    {
        var huge = Encoding.ASCII.GetBytes("[Window]\nWidth=1920\n" + new string(';', 1024 * 1024));
        await this.WriteFileAsync(huge).ConfigureAwait(false);
        await File.WriteAllTextAsync(this.ConfigPath + ".bak", "an older backup").ConfigureAwait(false);
        using var store = this.Store();

        var settings = await store.ReadAsync(Client, CancellationToken.None).ConfigureAwait(false);
        Assert.That(settings, Is.EqualTo(new GameSettings(1024, 768, true, "Eng", 5, 5)));
        Assert.That(new FileInfo(this.ConfigPath).Length, Is.EqualTo(huge.Length), "reading changes nothing");

        await store.WriteAsync(Client, settings, Server, CancellationToken.None).ConfigureAwait(false);

        Assert.That(await File.ReadAllBytesAsync(this.ConfigPath + ".bak").ConfigureAwait(false), Is.EqualTo(huge));
        Assert.That(
            await File.ReadAllTextAsync(this.ConfigPath).ConfigureAwait(false),
            Does.StartWith("[Window]\r\nWidth=1024\r\n").And.Contain("ServerPort=55901"));
        Assert.That(Directory.GetFiles(Path.GetDirectoryName(this.ConfigPath)!), Has.Length.EqualTo(2));
    }

    /// <summary>A file which cannot be read reads as the defaults, and writing keeps it as a backup.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AnUnreadableFileReadsAsDefaultsAndIsKeptAsABackupAsync()
    {
        var original = Encoding.ASCII.GetBytes("[Window]\nWidth=1920\n");
        await this.WriteFileAsync(original).ConfigureAwait(false);
        using var store = this.Store();

        // Held so that nobody else can read it, while it can still be renamed.
        var holder = new FileStream(this.ConfigPath, FileMode.Open, FileAccess.ReadWrite, FileShare.Delete);
        await using (holder.ConfigureAwait(false))
        {
            var settings = await store.ReadAsync(Client, CancellationToken.None).ConfigureAwait(false);
            Assert.That(settings.Width, Is.EqualTo(1024));

            await store.WriteAsync(Client, settings, Server, CancellationToken.None).ConfigureAwait(false);
        }

        Assert.That(await File.ReadAllBytesAsync(this.ConfigPath + ".bak").ConfigureAwait(false), Is.EqualTo(original));
        Assert.That(await File.ReadAllTextAsync(this.ConfigPath).ConfigureAwait(false), Does.Contain("ServerPort=55901"));
    }

    private IniGameConfigStore Store() => new(null, this.ApplicationData);

    private async Task WriteFileAsync(byte[] content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(this.ConfigPath)!);
        await File.WriteAllBytesAsync(this.ConfigPath, content).ConfigureAwait(false);
    }
}
