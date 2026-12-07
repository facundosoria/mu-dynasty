// <copyright file="IniGameConfigStoreServerTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Launch;

using System.Runtime.InteropServices;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.TestKit;

/// <summary>
/// Whatever the file holds, the game connects to the server which was written. The client reads the file with the
/// profile functions of Windows, so those are asked.
/// </summary>
[TestFixture]
[Platform("Win")]
public class IniGameConfigStoreServerTests
{
    private const string Section = "CONNECTION SETTINGS";
    private const string Official = "play.mu-dynasty.invalid";
    private const int OfficialPort = 55901;
    private const string Evil = "[CONNECTION SETTINGS]\r\nServerIP=evil.invalid\r\nServerPort=1\r\n";

    // Pieces of which hostile files are made: names, and everything which two readers could understand differently.
    private static readonly string[] Pieces =
    [
        "[", "]", Section, "[" + Section + "]", "ServerIP", "ServerPort", "ServerIP=evil.invalid", "=", "evil.invalid",
        "Other", " ", "\t", "\r", "\n", "\r\n", "\r\n", "\r\n", "\0", "\u0001", "\u000b", "\u000c", "\u001a", "\u0085",
        " ", "ï»¿", "ÿþ", ";", "\"", "'",
    ];

    /// <summary>Files which made Windows read another server than the one which was written.</summary>
    /// <param name="content">The file, one byte for each character.</param>
    /// <returns>The task.</returns>
    [TestCase("ï»¿[CONNECTION SETTINGS]\r\n" + Evil, TestName = "A mark of UTF-8 before a doubled section")]
    [TestCase("ï»¿ï»¿[CONNECTION SETTINGS]\r\n" + Evil, TestName = "Two marks of UTF-8")]
    [TestCase("[x]\r\nï»¿[CONNECTION SETTINGS]\r\n" + Evil, TestName = "A mark of UTF-8 in the middle")]
    [TestCase("[CONNECTION SETTINGS\r\nServerIP=evil.invalid\r\nServerPort=1\r\n", TestName = "A section which is not closed")]
    [TestCase("  [CONNECTION SETTINGS\r\nServerIP=evil.invalid\r\n[x]\r\n", TestName = "A section which is not closed, indented")]
    [TestCase("[CONNECTION SETTINGS]\r\n[CONNECTION SETTINGS\r\nServerIP=evil.invalid\r\n", TestName = "An unclosed section after a real one")]
    [TestCase("\u0001[CONNECTION SETTINGS]\r\nServerIP=evil.invalid\r\nServerPort=1\r\n", TestName = "A control character before a section")]
    [TestCase("[CONNECTION SETTINGS]\r\n\u0001ServerIP=evil.invalid\r\n\u000bServerPort=1\r\n", TestName = "A control character before a key")]
    [TestCase("[CONNECTION SETTINGS]\r\nServerIP\u0001=evil.invalid\r\n", TestName = "A control character after a key")]
    [TestCase("[CONNECTION SETTINGS]\r\n[x]\r\n[CONNECTION SETTINGS]\r\n" + Evil, TestName = "A section three times")]
    public Task TheGameGetsTheWrittenServerAsync(string content)
        => AssertTheGameGetsTheWrittenServerAsync(Encoding.Latin1.GetBytes(content));

    /// <summary>The same for files in UTF-16, with a mark of both byte orders or with none.</summary>
    /// <param name="bigEndian">The byte order.</param>
    /// <param name="mark">Whether the file starts with a byte order mark.</param>
    /// <returns>The task.</returns>
    [TestCase(false, true)]
    [TestCase(false, false)]
    [TestCase(true, true)]
    [TestCase(true, false)]
    public Task TheGameGetsTheWrittenServerFromUtf16Async(bool bigEndian, bool mark)
    {
        var encoding = new UnicodeEncoding(bigEndian, mark);
        return AssertTheGameGetsTheWrittenServerAsync([.. encoding.GetPreamble(), .. encoding.GetBytes(Evil)]);
    }

    /// <summary>
    /// A file which a player saved with an editor that adds a mark keeps its values, and the game reads them: with
    /// the mark of UTF-8, Windows would not find the first section.
    /// </summary>
    /// <param name="encodingName">The encoding of the file.</param>
    /// <returns>The task.</returns>
    [TestCase("utf-8")]
    [TestCase("utf-16")]
    [TestCase("utf-16BE")]
    public async Task AFileWithAMarkKeepsItsValuesAsync(string encodingName)
    {
        var encoding = Encoding.GetEncoding(encodingName);
        using var install = new TempInstall();
        using var store = new IniGameConfigStore(null, install.Root);
        var client = new ClientInfo(ManifestPath.Create("Main.exe"), "MU Dynasty", null);
        var path = store.GetConfigPath(client);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var text = "[CONNECTION SETTINGS]\r\nServerIP=localhost\r\nRelay=mine\r\n[LOGIN]\r\nLanguage=Spn\r\n";
        await File.WriteAllBytesAsync(path, [.. encoding.GetPreamble(), .. encoding.GetBytes(text)]).ConfigureAwait(false);

        var settings = await store.ReadAsync(client, CancellationToken.None).ConfigureAwait(false);
        await store.WriteAsync(client, settings, new ServerEndpoint(Official, OfficialPort), CancellationToken.None)
            .ConfigureAwait(false);

        var written = await File.ReadAllBytesAsync(path).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(written[0], Is.EqualTo((byte)'['), "no mark");
            Assert.That(settings.Language, Is.EqualTo("Spn"));
            Assert.That(ReadAsTheGame(path, Section, "ServerIP"), Is.EqualTo(Official));
            Assert.That(ReadAsTheGame(path, Section, "Relay"), Is.EqualTo("mine"));
            Assert.That(ReadAsTheGame(path, "LOGIN", "Language"), Is.EqualTo("Spn"));
        });
    }

    /// <summary>Many files made at random of the pieces above, always from the same seed.</summary>
    [Test]
    public void TheGameGetsTheWrittenServerFromRandomFiles()
    {
        using var install = new TempInstall();
        var path = Path.Combine(install.Root, "config.ini");
#pragma warning disable CA5394 // The files have to be the same in every run; nothing here is a secret.
        var random = new Random(20261130);
        for (var round = 0; round < 3000; round++)
        {
            var text = string.Concat(Enumerable.Range(0, random.Next(1, 40)).Select(_ => Pieces[random.Next(Pieces.Length)]));
            var bytes = random.Next(8) switch
            {
                0 => [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes(text)],
                1 => Encoding.Unicode.GetBytes(text),
                2 => [.. Encoding.Latin1.GetBytes(text), .. Encoding.Unicode.GetBytes(text)],
                _ => Encoding.Latin1.GetBytes(text),
            };
#pragma warning restore CA5394

            var document = IniDocument.Parse(bytes);
            document.Set(Section, "ServerIP", Official);
            document.Set(Section, "ServerPort", "55901");
            File.WriteAllBytes(path, document.ToBytes());

            var read = (ReadAsTheGame(path, Section, "ServerIP"), ReadAsTheGame(path, Section, "ServerPort"));
            Assert.That(read, Is.EqualTo((Official, "55901")), () => $"round {round}: {Convert.ToHexString(bytes)}");
        }
    }

    private static async Task AssertTheGameGetsTheWrittenServerAsync(byte[] hostile)
    {
        using var install = new TempInstall();
        using var store = new IniGameConfigStore(null, install.Root);
        var client = new ClientInfo(ManifestPath.Create("Main.exe"), "MU Dynasty", null);
        var path = store.GetConfigPath(client);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, hostile).ConfigureAwait(false);

        var settings = await store.ReadAsync(client, CancellationToken.None).ConfigureAwait(false);
        await store.WriteAsync(client, settings, new ServerEndpoint(Official, OfficialPort), CancellationToken.None)
            .ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(ReadAsTheGame(path, Section, "ServerIP"), Is.EqualTo(Official));
            Assert.That(ReadAsTheGame(path, Section, "ServerPort"), Is.EqualTo("55901"));
        });
    }

    private static string ReadAsTheGame(string path, string section, string key)
    {
        var buffer = new char[256];
        var length = GetPrivateProfileString(section, key, string.Empty, buffer, buffer.Length, path);
        return new string(buffer, 0, length);
    }

    // The function which GameConfig.cpp of the client calls.
    [DllImport("kernel32.dll", EntryPoint = "GetPrivateProfileStringW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetPrivateProfileString(
        string section, string key, string fallback, [Out] char[] value, int size, string path);
}
