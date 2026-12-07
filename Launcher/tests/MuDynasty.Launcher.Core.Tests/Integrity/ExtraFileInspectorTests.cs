// <copyright file="ExtraFileInspectorTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Integrity;

using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks the walk of the game folder and the classification of extra files.</summary>
[TestFixture]
public class ExtraFileInspectorTests
{
    private const string Mark = "[ZoneTransfer]\r\nZoneId=3\r\n";

    private static readonly VerifiedManifest Manifest = new ManifestBuilder().BuildVerified();

    /// <summary>Every rule, in the order of the contract: the first one which applies wins.</summary>
    /// <param name="path">The extra file.</param>
    /// <param name="content">Its text.</param>
    /// <param name="action">The expected action.</param>
    /// <param name="reason">The expected reason.</param>
    /// <returns>The task.</returns>
    [TestCase("screenshots/shot.jpg", "image", ExtraFileAction.Ignore, ExtraFileReason.Allowed)]
    [TestCase("screenshots/tool.dll", "MZ allowed", ExtraFileAction.Ignore, ExtraFileReason.Allowed)]
    [TestCase("MuError.log", "MZ allowed", ExtraFileAction.Ignore, ExtraFileReason.Allowed)]
    [TestCase("dinput8.dll", "MZ proxy", ExtraFileAction.Block, ExtraFileReason.BlockedPattern)]
    [TestCase("version.dll", "MZ proxy", ExtraFileAction.Block, ExtraFileReason.BlockedPattern)]
    [TestCase("opengl32.dll", "not even code", ExtraFileAction.Block, ExtraFileReason.BlockedPattern)]
    [TestCase("tools/Hack.EXE", "MZ", ExtraFileAction.Block, ExtraFileReason.BlockedPattern)]
    [TestCase("Data/inject.asi", "x", ExtraFileAction.Block, ExtraFileReason.BlockedPattern)]
    [TestCase("notas.txt", "MZ hidden program", ExtraFileAction.Block, ExtraFileReason.PortableExecutable)]
    [TestCase("Data/World1/fake.ozj", "MZ", ExtraFileAction.Block, ExtraFileReason.PortableExecutable)]
    [TestCase("Main.exe.bak", "MZ", ExtraFileAction.Block, ExtraFileReason.PortableExecutable)]
    [TestCase("Data/World1/extra.ozj", "map", ExtraFileAction.Quarantine, ExtraFileReason.UnlistedData)]
    [TestCase("notas.txt", "just notes", ExtraFileAction.Warn, ExtraFileReason.Unknown)]
    [TestCase("empty.txt", "", ExtraFileAction.Warn, ExtraFileReason.Unknown)]
    [TestCase("short.txt", "M", ExtraFileAction.Warn, ExtraFileReason.Unknown)]
    [TestCase("lower.txt", "mz", ExtraFileAction.Warn, ExtraFileReason.Unknown)]
    [TestCase("sub/settings.LOCAL", "x", ExtraFileAction.Block, ExtraFileReason.DllRedirection)]
    [TestCase("screenshots/a.local", "x", ExtraFileAction.Block, ExtraFileReason.DllRedirection)]
    public async Task ExtraFileIsClassifiedAsync(string path, string content, ExtraFileAction action, ExtraFileReason reason)
    {
        using var install = CreateInstall();
        install.WriteGameFile(path, Encoding.ASCII.GetBytes(content));

        var findings = await InspectAsync(install).ConfigureAwait(false);

        Assert.That(findings, Is.EqualTo(new[] { new ExtraFileFinding(path, action, reason) }));
    }

    /// <summary>The files of the manifest are not extra, whatever the case of their names on disk.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ManifestFilesAreNotExtraAsync()
    {
        using var install = CreateInstall();
        File.Move(install.GamePath("Main.exe"), install.GamePath("main.tmp"));
        File.Move(install.GamePath("main.tmp"), install.GamePath("MAIN.EXE"));

        Assert.That(await InspectAsync(install).ConfigureAwait(false), Is.Empty);
    }

    /// <summary>A redirection folder is reported once, as a whole.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RedirectionFolderIsReportedAsAWholeAsync()
    {
        using var install = CreateInstall();
        install.WriteGameFile("Main.exe.local/version.dll", "MZ"u8.ToArray());
        install.WriteGameFile("Data/Other.Local/readme.txt", "x"u8.ToArray());

        var findings = await InspectAsync(install).ConfigureAwait(false);

        Assert.That(findings, Is.EquivalentTo(new[]
        {
            new ExtraFileFinding("Main.exe.local", ExtraFileAction.Block, ExtraFileReason.DllRedirection),
            new ExtraFileFinding("Data/Other.Local", ExtraFileAction.Block, ExtraFileReason.DllRedirection),
        }));
    }

    /// <summary>Hidden and system files are found too.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task HiddenFilesAreFoundAsync()
    {
        using var install = CreateInstall();
        install.WriteGameFile("secret/winmm.dll", "MZ"u8.ToArray());
        File.SetAttributes(install.GamePath("secret/winmm.dll"), FileAttributes.Hidden | FileAttributes.System);
        File.SetAttributes(install.GamePath("secret"), FileAttributes.Directory | FileAttributes.Hidden);

        var findings = await InspectAsync(install).ConfigureAwait(false);

        Assert.That(findings.Single().RelativePath, Is.EqualTo("secret/winmm.dll"));
    }

    /// <summary>A name which Windows would normalize to another file is still seen as it is.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NameWithTrailingDotIsNotMistakenForAListedFileAsync()
    {
        using var install = CreateInstall();
        var path = @"\\?\" + install.GamePath("Main.exe") + ".";
        await File.WriteAllTextAsync(path, "MZ twin").ConfigureAwait(false);
        try
        {
            var findings = await InspectAsync(install).ConfigureAwait(false);

            Assert.That(
                findings,
                Is.EqualTo(new[] { new ExtraFileFinding("Main.exe.", ExtraFileAction.Block, ExtraFileReason.PortableExecutable) }));
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Named streams block, on listed files, folders, extra files and the game folder itself.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AlternateDataStreamsBlockAsync()
    {
        using var install = CreateInstall();
        TestLinks.RequireNtfs(install);
        install.WriteGameFile("notas.txt", "notes"u8.ToArray());
        await File.WriteAllTextAsync(install.GamePath("Main.exe") + ":x", "MZ").ConfigureAwait(false);
        await File.WriteAllTextAsync(install.GamePath("Data") + ":folder", "x").ConfigureAwait(false);
        await File.WriteAllTextAsync(install.GamePath("notas.txt") + ":hidden", "x").ConfigureAwait(false);
        await File.WriteAllTextAsync(install.Layout.GameDirectory + ":root", "x").ConfigureAwait(false);

        var findings = await InspectAsync(install).ConfigureAwait(false);

        Assert.That(findings, Is.EquivalentTo(new[]
        {
            Stream("Main.exe:x"),
            Stream("Data:folder"),
            Stream("notas.txt:hidden"),
            Stream(".:root"),
            new ExtraFileFinding("notas.txt", ExtraFileAction.Warn, ExtraFileReason.Unknown),
        }));
        var paths = findings.Select(finding => finding.RelativePath).ToList();
        Assert.That(paths.IndexOf("notas.txt:hidden"), Is.LessThan(paths.IndexOf("notas.txt")));
    }

    /// <summary>
    /// A valid download mark is not reported, wherever it is: Windows adds it to everything extracted from a
    /// downloaded archive.
    /// </summary>
    /// <param name="name">The stream name, which has no case.</param>
    /// <param name="content">The mark.</param>
    /// <returns>The task.</returns>
    [TestCase("Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\n")]
    [TestCase("zone.identifier", "[ZoneTransfer]\nZoneId=3\nReferrerUrl=C:\\Descargas\\MU Dynasty.zip\n")]
    [TestCase("Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\nHostUrl=https://example.invalid/a?b=c")]
    public async Task DownloadMarkIsNotReportedAsync(string name, string content)
    {
        using var install = CreateInstall();
        TestLinks.RequireNtfs(install);
        await File.WriteAllTextAsync(install.GamePath("Main.exe") + ":" + name, content).ConfigureAwait(false);
        await File.WriteAllTextAsync(install.GamePath("Data") + ":" + name, content).ConfigureAwait(false);
        await File.WriteAllTextAsync(install.Layout.GameDirectory + ":" + name, content).ConfigureAwait(false);

        Assert.That(await InspectAsync(install).ConfigureAwait(false), Is.Empty);
    }

    /// <summary>An extra file with a download mark is still classified as itself.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DownloadMarkDoesNotExcuseItsFileAsync()
    {
        using var install = CreateInstall();
        TestLinks.RequireNtfs(install);
        install.WriteGameFile("version.dll", "MZ"u8.ToArray());
        await File.WriteAllTextAsync(install.GamePath("version.dll") + ":Zone.Identifier", Mark).ConfigureAwait(false);

        var findings = await InspectAsync(install).ConfigureAwait(false);

        Assert.That(
            findings,
            Is.EqualTo(new[] { new ExtraFileFinding("version.dll", ExtraFileAction.Block, ExtraFileReason.BlockedPattern) }));
    }

    /// <summary>Another stream blocks, also next to a download mark and with the same content.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task OtherStreamNextToADownloadMarkBlocksAsync()
    {
        using var install = CreateInstall();
        TestLinks.RequireNtfs(install);
        await File.WriteAllTextAsync(install.GamePath("Main.exe") + ":Zone.Identifier", Mark).ConfigureAwait(false);
        await File.WriteAllTextAsync(install.GamePath("Main.exe") + ":x", Mark).ConfigureAwait(false);

        var findings = await InspectAsync(install).ConfigureAwait(false);

        Assert.That(findings, Is.EqualTo(new[] { Stream("Main.exe:x") }));
    }

    /// <summary>A stream with the name of the mark but not its size or content blocks.</summary>
    /// <param name="content">The start of the stream.</param>
    /// <param name="length">The length to which it is filled up with letters of a value.</param>
    /// <returns>The task.</returns>
    [TestCase("[ZoneTransfer]\r\nZoneId=3\r\nHostUrl=", 5 * 1024)]
    [TestCase("[ZoneTransfer]\r\nZoneId=3\r\nHostUrl=", (4 * 1024) + 1)]
    [TestCase("MZ hidden program", 0)]
    [TestCase("", 0)]
    public async Task FalseDownloadMarkBlocksAsync(string content, int length)
    {
        using var install = CreateInstall();
        TestLinks.RequireNtfs(install);
        await File.WriteAllTextAsync(install.GamePath("Main.exe") + ":Zone.Identifier", content.PadRight(length, 'a'))
            .ConfigureAwait(false);

        var findings = await InspectAsync(install).ConfigureAwait(false);

        Assert.That(findings, Is.EqualTo(new[] { Stream("Main.exe:Zone.Identifier") }));
    }

    /// <summary>A marked game folder blocks, and so do both of two files which differ only in case.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TwinsInAMarkedFolderBlockAsync()
    {
        using var install = new TempInstall();
        TestLinks.RequireNtfs(install);
        TestLinks.MakeCaseSensitive(install.Layout.GameDirectory);
        install.WriteGameFile("Main.exe", "MZ test entry point"u8.ToArray());
        install.WriteGameFile("main.exe", "MZ cheat"u8.ToArray());
        await File.WriteAllTextAsync(install.GamePath("main.exe") + ":y", "y").ConfigureAwait(false);

        var findings = await InspectAsync(install).ConfigureAwait(false);

        Assert.That(findings, Is.EquivalentTo(new[]
        {
            CaseSensitive("."),
            CaseSensitive("Main.exe"),
            CaseSensitive("main.exe"),
            Stream("main.exe:y"),
        }));
        var paths = findings.Select(finding => finding.RelativePath).ToList();
        Assert.That(paths.IndexOf("main.exe:y"), Is.LessThan(paths.IndexOf("main.exe")));
    }

    /// <summary>A marked subfolder blocks even without twins, and its files are classified as usual.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task MarkedSubfolderBlocksAsync()
    {
        using var install = new TempInstall();
        TestLinks.RequireNtfs(install);
        Directory.CreateDirectory(install.GamePath("Data"));
        TestLinks.MakeCaseSensitive(install.GamePath("Data"));
        foreach (var file in new ManifestBuilder().Files)
        {
            install.WriteGameFile(file.Path, file.Content.ToArray());
        }

        install.WriteGameFile("Data/extra.ozj", [1]);

        var findings = await InspectAsync(install).ConfigureAwait(false);

        // "Local" was created inside of the marked folder and inherits the mark.
        Assert.That(findings, Is.EquivalentTo(new[]
        {
            CaseSensitive("Data"),
            CaseSensitive("Data/Local"),
            new ExtraFileFinding("Data/extra.ozj", ExtraFileAction.Quarantine, ExtraFileReason.UnlistedData),
        }));
    }

    /// <summary>
    /// "S" and the long s are two names for Windows: in an ordinary folder both files are classified as usual.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NamesWhichWindowsKeepsApartAreNoTwinsAsync()
    {
        using var install = CreateInstall();
        install.WriteGameFile("Data/S.ozj", [1]);
        install.WriteGameFile("Data/\u017f.ozj", [2]);

        var findings = await InspectAsync(install).ConfigureAwait(false);

        Assert.That(findings, Is.EquivalentTo(new[]
        {
            new ExtraFileFinding("Data/S.ozj", ExtraFileAction.Quarantine, ExtraFileReason.UnlistedData),
            new ExtraFileFinding("Data/\u017f.ozj", ExtraFileAction.Quarantine, ExtraFileReason.UnlistedData),
        }));
    }

    /// <summary>Folders without the mark give no such finding.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UnmarkedFoldersDoNotBlockAsync()
    {
        using var install = CreateInstall();
        Directory.CreateDirectory(install.GamePath("empty/inner"));

        Assert.That(await InspectAsync(install).ConfigureAwait(false), Is.Empty);
        Assert.That(CaseSensitivity.IsMarked(ExtendedPath.From(install.Layout.GameDirectory)), Is.False);
    }

    /// <summary>
    /// A file reached through the second spelling of a folder is not the listed file either: it is extra and can
    /// be isolated, while the twin folders block.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FileOfATwinFolderIsExtraAsync()
    {
        using var install = new TempInstall();
        TestLinks.RequireNtfs(install);
        TestLinks.MakeCaseSensitive(install.Layout.GameDirectory);
        foreach (var file in new ManifestBuilder().Files)
        {
            install.WriteGameFile(file.Path, file.Content.ToArray());
        }

        install.WriteGameFile("data/Local/Item.bmd", "other table"u8.ToArray());

        var findings = await InspectAsync(install).ConfigureAwait(false);

        var impostor = new ExtraFileFinding("data/Local/Item.bmd", ExtraFileAction.Quarantine, ExtraFileReason.UnlistedData);
        Assert.That(findings, Is.EquivalentTo(new[]
        {
            CaseSensitive("."),
            CaseSensitive("Data"),
            CaseSensitive("data"),
            CaseSensitive("Data/Local"),
            CaseSensitive("data/Local"),
            impostor,
        }));

        await new FolderQuarantine(new FixedTimeProvider())
            .IsolateAsync(install.Layout, impostor, CancellationToken.None)
            .ConfigureAwait(false);

        Assert.That(File.Exists(install.GamePath("data/Local/Item.bmd")), Is.False);
        Assert.That(File.Exists(install.GamePath("Data/Local/Item.bmd")), Is.True);
    }

    /// <summary>A junction is reported and not entered, also in place of a manifest folder or with a ".local" name.</summary>
    /// <param name="link">The path of the junction.</param>
    /// <returns>The task.</returns>
    [TestCase("linked")]
    [TestCase("Data/World9")]
    [TestCase("Main.exe.local")]
    [TestCase("screenshots")]
    public async Task JunctionIsNotFollowedAsync(string link)
    {
        using var install = CreateInstall();
        TestLinks.RequireNtfs(install);
        var outside = TestLinks.CreateOutsideFolder(install);
        TestLinks.CreateJunction(install.GamePath(link), outside);

        var findings = await InspectAsync(install).ConfigureAwait(false);

        Assert.That(
            findings,
            Is.EqualTo(new[] { new ExtraFileFinding(link, ExtraFileAction.Block, ExtraFileReason.ReparsePoint) }));
        TestLinks.AssertUntouched(outside);
    }

    /// <summary>A game folder which is itself a junction is reported without being entered.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task LinkedGameFolderBlocksAsync()
    {
        using var install = new TempInstall();
        TestLinks.RequireNtfs(install);
        var outside = TestLinks.CreateOutsideFolder(install);
        Directory.Delete(install.Layout.GameDirectory);
        TestLinks.CreateJunction(install.Layout.GameDirectory, outside);

        var findings = await InspectAsync(install).ConfigureAwait(false);

        Assert.That(
            findings,
            Is.EqualTo(new[] { new ExtraFileFinding(".", ExtraFileAction.Block, ExtraFileReason.ReparsePoint) }));
    }

    /// <summary>A symbolic link which replaces a listed file blocks.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SymbolicLinkBlocksAsync()
    {
        using var install = CreateInstall();
        var outside = TestLinks.CreateOutsideFolder(install);
        File.Delete(install.GamePath("Main.exe"));
        TestLinks.CreateFileSymbolicLink(install.GamePath("Main.exe"), Path.Combine(outside, "keep.dll"));

        var findings = await InspectAsync(install).ConfigureAwait(false);

        Assert.That(
            findings,
            Is.EqualTo(new[] { new ExtraFileFinding("Main.exe", ExtraFileAction.Block, ExtraFileReason.ReparsePoint) }));
    }

    /// <summary>Without a game folder there is nothing extra.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task MissingGameFolderIsEmptyAsync()
    {
        using var install = new TempInstall();
        Directory.Delete(install.Layout.GameDirectory);

        Assert.That(await InspectAsync(install).ConfigureAwait(false), Is.Empty);
    }

    /// <summary>Cancelling stops the inspection.</summary>
    [Test]
    public void CancellationIsHonored()
    {
        using var install = CreateInstall();

        Assert.That(
            async () => await new ExtraFileInspector()
                .InspectAsync(install.Layout, Manifest, new CancellationToken(true)).ConfigureAwait(false),
            Throws.InstanceOf<OperationCanceledException>());
    }

    private static ExtraFileFinding CaseSensitive(string path)
        => new(path, ExtraFileAction.Block, ExtraFileReason.CaseSensitiveDirectory);

    private static ExtraFileFinding Stream(string path)
        => new(path, ExtraFileAction.Block, ExtraFileReason.AlternateDataStream);

    private static TempInstall CreateInstall()
        => new(new ManifestBuilder().Files.Select(file => (file.Path, file.Content.ToArray())));

    private static async Task<IReadOnlyList<ExtraFileFinding>> InspectAsync(TempInstall install)
        => await new ExtraFileInspector().InspectAsync(install.Layout, Manifest, CancellationToken.None).ConfigureAwait(false);
}
