// <copyright file="ConfigAttackTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Attacks;

using System.Runtime.InteropServices;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;

/// <summary>
/// A11: a config.ini which sends the player to another server. The client reads it with the profile functions of
/// Windows, so those say what the game would connect to after the launcher wrote the file.
/// </summary>
[TestFixture]
[Category("Attack")]
[Platform("Win")]
public class ConfigAttackTests
{
    private const string Section = "CONNECTION SETTINGS";
    private const string Official = "play.mu-dynasty.invalid";
    private const string Evil = "evil.invalid";
    private const int OfficialPort = 44405;

    /// <summary>A11: an edited address is replaced with the one of the signed manifest.</summary>
    /// <param name="content">The file of the attacker.</param>
    /// <returns>The task.</returns>
    [TestCase("[CONNECTION SETTINGS]\r\nServerIP=evil.invalid\r\nServerPort=1\r\n")]
    [TestCase("[connection settings]\r\nserverip = \"evil.invalid\"\r\nSERVERPORT=1\r\n")]
    [TestCase("[CONNECTION SETTINGS]\r\n  ServerIP\t=\tevil.invalid\r\n")]
    [TestCase("[CONNECTION SETTINGS]\r\nServerIP=evil.invalid\r\nServerIP=evil.invalid\r\n")]
    [TestCase("[CONNECTION SETTINGS]\r\n[x]\r\n[CONNECTION SETTINGS]\r\nServerIP=evil.invalid\r\nServerPort=1\r\n")]
    [TestCase("[CONNECTION SETTINGS]\nServerIP=evil.invalid\n")]
    [TestCase("[CONNECTION SETTINGS]\rServerIP=evil.invalid\r")]
    [TestCase(";[CONNECTION SETTINGS]\r\n[CONNECTION SETTINGS]\r\n;ServerIP=a\r\nServerIP=evil.invalid")]
    public Task A11AnEditedServerIsReplacedAsync(string content)
        => AssertTheGameGetsTheOfficialServerAsync(Encoding.ASCII.GetBytes(content));

    /// <summary>A11: the same in a file with a UTF-16 byte order mark, which Windows understands.</summary>
    /// <returns>The task.</returns>
    [Test]
    public Task A11AnEditedServerInAUtf16FileIsReplacedAsync()
        => AssertTheGameGetsTheOfficialServerAsync(
            [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("[CONNECTION SETTINGS]\r\nServerIP=evil.invalid\r\n")]);

    /// <summary>A11: spaces inside the brackets of a section do not make the launcher write where the game does not read.</summary>
    /// <returns>The task.</returns>
    [Test]
    public Task A11SpacesInsideTheBracketsDoNotKeepTheEvilServerAsync()
        => AssertTheGameGetsTheOfficialServerAsync(Encoding.ASCII.GetBytes(
            "[ CONNECTION SETTINGS ]\r\n[CONNECTION SETTINGS]\r\nServerIP=evil.invalid\r\nServerPort=1\r\n"));

    /// <summary>
    /// A11: a file with a UTF-8 byte order mark. Windows does not understand the mark, takes the first header for text
    /// and reads the second section, so the launcher must not leave the official address only in the first one.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public Task A11AUtf8MarkDoesNotKeepTheEvilServerAsync()
        => AssertTheGameGetsTheOfficialServerAsync(
            [
                .. Encoding.UTF8.GetPreamble(),
                .. Encoding.ASCII.GetBytes(
                    "[CONNECTION SETTINGS]\r\n[CONNECTION SETTINGS]\r\nServerIP=evil.invalid\r\nServerPort=1\r\n"),
            ]);

    /// <summary>
    /// V1: a section header which is not closed. Windows takes the line for the header, so the launcher has to write
    /// into that section; one which it added at the end would never be read.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public Task V1AnUnclosedHeaderDoesNotKeepTheEvilServerAsync()
        => AssertTheGameGetsTheOfficialServerAsync(Encoding.ASCII.GetBytes(
            "[CONNECTION SETTINGS\r\nServerIP=evil.invalid\r\nServerPort=1\r\n"));

    /// <summary>A11: "Play" writes the server of the manifest over a changed file.</summary>
    /// <returns>The task.</returns>
    [Test]
    [Category("Slow")]
    public async Task A11PlayRewritesTheServerAsync()
    {
        await using var harness = await AttackHarness.InstallAsync().ConfigureAwait(false);
        var path = Path.Combine(harness.ApplicationData, "MuMain", "MU Dynasty", "config.ini");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, $"[{Section}]\r\nServerIP={Evil}\r\nServerPort=1\r\n", Encoding.ASCII).ConfigureAwait(false);
        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);

        await workflow.PressAsync().ConfigureAwait(false);
        await AttackHarness.ReportAsync(harness).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(workflow.Current.Phase, Is.AnyOf(LauncherPhase.Playing, LauncherPhase.Ready));
            Assert.That(ReadAsTheGame(path, "ServerIP"), Is.EqualTo(Official));
            Assert.That(ReadAsTheGame(path, "ServerPort"), Is.EqualTo("44405"));
        });
    }

    private static async Task AssertTheGameGetsTheOfficialServerAsync(byte[] hostile)
    {
        using var install = new TempInstall();
        using var store = new IniGameConfigStore(null, install.Root);
        var client = new ClientInfo(ManifestPath.Create("Main.exe"), "MU Dynasty", null);
        var path = store.GetConfigPath(client);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, hostile).ConfigureAwait(false);

        var settings = await store.ReadAsync(client, CancellationToken.None).ConfigureAwait(false);
        await store.WriteAsync(client, settings, new ServerEndpoint(Official, OfficialPort), CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(ReadAsTheGame(path, "ServerIP"), Is.EqualTo(Official));
            Assert.That(ReadAsTheGame(path, "ServerPort"), Is.EqualTo("44405"));
        });
    }

    private static string ReadAsTheGame(string path, string key)
    {
        var buffer = new char[256];
        var length = GetPrivateProfileString(Section, key, string.Empty, buffer, buffer.Length, path);
        return new string(buffer, 0, length);
    }

    // The function which GameConfig.cpp of the client calls.
    [DllImport("kernel32.dll", EntryPoint = "GetPrivateProfileStringW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetPrivateProfileString(
        string section, string key, string fallback, [Out] char[] value, int size, string path);
}
