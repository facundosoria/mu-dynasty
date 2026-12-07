// <copyright file="FolderQuarantineTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Integrity;

using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks that isolating and deleting work and never touch anything outside of the installation.</summary>
[TestFixture]
public class FolderQuarantineTests
{
    private const string SomeId = "20261201T000000-abcdef";

    private readonly FolderQuarantine _quarantine = new(new FixedTimeProvider());

    /// <summary>A file leaves the game folder, is listed and can be deleted.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FileIsIsolatedListedAndDeletedAsync()
    {
        using var install = new TempInstall([("sub/version.dll", "MZ proxy"u8.ToArray())]);
        var finding = Finding("sub/version.dll", ExtraFileReason.BlockedPattern);

        var entry = await this.IsolateAsync(install, finding).ConfigureAwait(false);

        Assert.That(File.Exists(install.GamePath("sub/version.dll")), Is.False);
        Assert.That(await File.ReadAllTextAsync(ContentPath(install, entry)).ConfigureAwait(false), Is.EqualTo("MZ proxy"));
        Assert.That(entry.Id, Does.Match("^20261201T000000-[a-z0-9]{6}$"));
        Assert.That(entry.OriginalRelativePath, Is.EqualTo("sub/version.dll"));
        Assert.That(entry.Reason, Is.EqualTo(ExtraFileReason.BlockedPattern));
        Assert.That(entry.MovedAt, Is.EqualTo(TestClock.Now));
        Assert.That(entry.Size, Is.EqualTo("MZ proxy".Length));
        Assert.That(await this.ListAsync(install).ConfigureAwait(false), Is.EqualTo(new[] { entry }));

        await this.DeleteAsync(install, entry).ConfigureAwait(false);
        await this.DeleteAsync(install, entry).ConfigureAwait(false);

        Assert.That(await this.ListAsync(install).ConfigureAwait(false), Is.Empty);
        Assert.That(Directory.GetFileSystemEntries(install.Layout.QuarantineDirectory), Is.Empty);
    }

    /// <summary>The read-only attribute and an unusual name protect nothing.</summary>
    /// <param name="name">The file name.</param>
    /// <returns>The task.</returns>
    [TestCase("readonly.dll")]
    [TestCase("trailing.dll.")]
    [TestCase("entry.json")]
    public async Task UnusualFileCanBeIsolatedAndDeletedAsync(string name)
    {
        using var install = new TempInstall();
        var path = @"\\?\" + Path.Combine(install.Layout.GameDirectory, name);
        await File.WriteAllTextAsync(path, "MZ").ConfigureAwait(false);
        File.SetAttributes(path, FileAttributes.ReadOnly);

        var entry = await this.IsolateAsync(install, Finding(name, ExtraFileReason.BlockedPattern)).ConfigureAwait(false);

        Assert.That(File.Exists(path), Is.False);
        Assert.That(await this.ListAsync(install).ConfigureAwait(false), Is.EqualTo(new[] { entry }));
        await this.DeleteAsync(install, entry).ConfigureAwait(false);
        Assert.That(Directory.GetFileSystemEntries(install.Layout.QuarantineDirectory), Is.Empty);
    }

    /// <summary>A stream is copied and removed; its file stays as it was.</summary>
    /// <param name="readOnly">Whether the file is read-only.</param>
    /// <returns>The task.</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task StreamIsRemovedFromItsFileAsync(bool readOnly)
    {
        using var install = new TempInstall([("Main.exe", "MZ main"u8.ToArray())]);
        TestLinks.RequireNtfs(install);
        var stream = install.GamePath("Main.exe") + ":x";
        await File.WriteAllTextAsync(stream, "payload").ConfigureAwait(false);
        if (readOnly)
        {
            File.SetAttributes(install.GamePath("Main.exe"), FileAttributes.ReadOnly);
        }

        var entry = await this.IsolateAsync(install, Finding("Main.exe:x", ExtraFileReason.AlternateDataStream))
            .ConfigureAwait(false);

        Assert.That(File.Exists(stream), Is.False);
        Assert.That(await File.ReadAllTextAsync(install.GamePath("Main.exe")).ConfigureAwait(false), Is.EqualTo("MZ main"));
        Assert.That(await File.ReadAllTextAsync(ContentPath(install, entry)).ConfigureAwait(false), Is.EqualTo("payload"));
        Assert.That(entry.Size, Is.EqualTo("payload".Length));
        Assert.That(entry.OriginalRelativePath, Is.EqualTo("Main.exe:x"));
    }

    /// <summary>Removing a stream leaves the attributes of its file exactly as they were.</summary>
    /// <param name="attributes">The attributes of the file.</param>
    /// <returns>The task.</returns>
    [TestCase(FileAttributes.ReadOnly)]
    [TestCase(FileAttributes.ReadOnly | FileAttributes.Hidden | FileAttributes.System)]
    [TestCase(FileAttributes.Normal)]
    [TestCase(FileAttributes.Hidden)]
    public async Task StreamRemovalKeepsTheAttributesAsync(FileAttributes attributes)
    {
        using var install = new TempInstall([("Main.exe", "MZ main"u8.ToArray())]);
        TestLinks.RequireNtfs(install);
        var file = install.GamePath("Main.exe");
        await File.WriteAllTextAsync(file + ":x", "payload").ConfigureAwait(false);
        File.SetAttributes(file, attributes);
        var before = File.GetAttributes(file);

        await this.IsolateAsync(install, Finding("Main.exe:x", ExtraFileReason.AlternateDataStream)).ConfigureAwait(false);

        Assert.That(File.Exists(file + ":x"), Is.False);
        Assert.That(File.GetAttributes(file), Is.EqualTo(before));
    }

    /// <summary>Only a real folder at the expected place can be pinned as a folder.</summary>
    [Test]
    public void OnlyARealFolderIsPinnedAsAFolder()
    {
        using var install = new TempInstall([("file", [1])]);
        TestLinks.RequireNtfs(install);
        var outside = TestLinks.CreateOutsideFolder(install);
        TestLinks.CreateJunction(install.GamePath("linked"), outside);
        Directory.CreateDirectory(install.GamePath("real"));
        var game = ExtendedPath.From(install.Layout.GameDirectory);
        var gameFinal = PinnedHandle.ResolveDirectory(game);
        void PinFolder(string name)
        {
            using var pinned = PinnedHandle.PinDirectory(ExtendedPath.Append(game, name), ExtendedPath.Append(gameFinal, name));
        }

        Assert.That(() => PinFolder("real"), Throws.Nothing);
        Assert.That(() => PinFolder("linked"), Throws.InstanceOf<IOException>());
        Assert.That(() => PinFolder("file"), Throws.InstanceOf<IOException>());
        TestLinks.AssertUntouched(outside);
    }

    /// <summary>An id which is already taken neither overwrites the folder of that name nor removes it.</summary>
    /// <param name="isLink">Whether the taken name is a junction to a folder outside.</param>
    /// <returns>The task.</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task TakenIdLeavesTheExistingFolderAsync(bool isLink)
    {
        using var install = new TempInstall([("a.txt", [1]), ("b.txt", [2])]);
        TestLinks.RequireNtfs(install);
        var outside = TestLinks.CreateOutsideFolder(install);
        var quarantine = new FolderQuarantine(new FixedTimeProvider(), () => "abcdef");
        var taken = Path.Combine(install.Layout.QuarantineDirectory, SomeId);
        QuarantineEntry[] expected = [];
        if (isLink)
        {
            TestLinks.CreateJunction(taken, outside);
        }
        else
        {
            expected =
            [
                await quarantine
                    .IsolateAsync(install.Layout, Finding("a.txt", ExtraFileReason.Unknown), CancellationToken.None)
                    .ConfigureAwait(false),
            ];
        }

        Assert.That(
            async () => await quarantine
                .IsolateAsync(install.Layout, Finding("b.txt", ExtraFileReason.Unknown), CancellationToken.None)
                .ConfigureAwait(false),
            Throws.InstanceOf<IOException>());

        Assert.That(File.Exists(install.GamePath("b.txt")), Is.True);
        Assert.That(Directory.Exists(taken), Is.True);
        TestLinks.AssertUntouched(outside);
        Assert.That(await this.ListAsync(install).ConfigureAwait(false), Is.EqualTo(expected));
    }

    /// <summary>Case sensitivity is not something to isolate: nothing is touched.</summary>
    /// <param name="path">The path of the finding.</param>
    [TestCase(".")]
    [TestCase("Data")]
    [TestCase("Data/file")]
    public void CaseSensitiveFindingCannotBeIsolated(string path)
    {
        using var install = new TempInstall([("Data/file", [1])]);

        Assert.That(
            async () => await this.IsolateAsync(install, Finding(path, ExtraFileReason.CaseSensitiveDirectory)).ConfigureAwait(false),
            Throws.InstanceOf<NotSupportedException>());
        Assert.That(File.Exists(install.GamePath("Data/file")), Is.True);
        Assert.That(Directory.GetFileSystemEntries(install.Layout.QuarantineDirectory), Is.Empty);
    }

    /// <summary>The streams of folders and of the game folder can be removed.</summary>
    /// <param name="folder">The relative folder.</param>
    /// <returns>The task.</returns>
    [TestCase("Data")]
    [TestCase(".")]
    public async Task StreamIsRemovedFromAFolderAsync(string folder)
    {
        using var install = new TempInstall([("Data/keep.bmd", [1])]);
        TestLinks.RequireNtfs(install);
        var stream = (folder == "." ? install.Layout.GameDirectory : install.GamePath(folder)) + ":s";
        await File.WriteAllTextAsync(stream, "payload").ConfigureAwait(false);

        await this.IsolateAsync(install, Finding($"{folder}:s", ExtraFileReason.AlternateDataStream)).ConfigureAwait(false);

        Assert.That(File.Exists(stream), Is.False);
        Assert.That(File.Exists(install.GamePath("Data/keep.bmd")), Is.True);
    }

    /// <summary>Only a junction is removed; its target stays, and entry.json says where it pointed.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task JunctionIsRemovedWithoutTouchingItsTargetAsync()
    {
        using var install = new TempInstall();
        TestLinks.RequireNtfs(install);
        var outside = TestLinks.CreateOutsideFolder(install);
        TestLinks.CreateJunction(install.GamePath("linked"), outside);

        var entry = await this.IsolateAsync(install, Finding("linked", ExtraFileReason.ReparsePoint)).ConfigureAwait(false);

        Assert.That(Path.Exists(install.GamePath("linked")), Is.False);
        var document = await File.ReadAllTextAsync(DocumentPath(install, entry)).ConfigureAwait(false);
        Assert.That(document, Does.Contain("\"linkTarget\"").And.Contain("outside"));
        await this.DeleteAsync(install, entry).ConfigureAwait(false);
        TestLinks.AssertUntouched(outside);
    }

    /// <summary>A linked game folder is removed as a link.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task LinkedGameFolderIsRemovedAsALinkAsync()
    {
        using var install = new TempInstall();
        TestLinks.RequireNtfs(install);
        var outside = TestLinks.CreateOutsideFolder(install);
        Directory.Delete(install.Layout.GameDirectory);
        TestLinks.CreateJunction(install.Layout.GameDirectory, outside);

        await this.IsolateAsync(install, Finding(".", ExtraFileReason.ReparsePoint)).ConfigureAwait(false);

        Assert.That(Path.Exists(install.Layout.GameDirectory), Is.False);
        TestLinks.AssertUntouched(outside);
    }

    /// <summary>A symbolic link to a file is removed; its target stays.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SymbolicLinkIsRemovedWithoutTouchingItsTargetAsync()
    {
        using var install = new TempInstall();
        var outside = TestLinks.CreateOutsideFolder(install);
        TestLinks.CreateFileSymbolicLink(install.GamePath("link.dll"), Path.Combine(outside, "keep.dll"));

        await this.IsolateAsync(install, Finding("link.dll", ExtraFileReason.ReparsePoint)).ConfigureAwait(false);

        Assert.That(Path.Exists(install.GamePath("link.dll")), Is.False);
        TestLinks.AssertUntouched(outside);
    }

    /// <summary>A redirection folder moves as a whole; deleting it does not follow the links inside.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FolderIsMovedAndDeletedWithoutFollowingLinksAsync()
    {
        using var install = new TempInstall([("Main.exe.local/a/version.dll", [1, 2, 3])]);
        TestLinks.RequireNtfs(install);
        var outside = TestLinks.CreateOutsideFolder(install);
        TestLinks.CreateJunction(install.GamePath("Main.exe.local/a/linked"), outside);

        var entry = await this.IsolateAsync(install, Finding("Main.exe.local", ExtraFileReason.DllRedirection))
            .ConfigureAwait(false);

        Assert.That(Directory.Exists(install.GamePath("Main.exe.local")), Is.False);
        Assert.That(File.Exists(Path.Combine(ContentPath(install, entry), "a", "version.dll")), Is.True);
        Assert.That(entry.Size, Is.EqualTo(3));

        await this.DeleteAsync(install, entry).ConfigureAwait(false);

        Assert.That(Directory.GetFileSystemEntries(install.Layout.QuarantineDirectory), Is.Empty);
        TestLinks.AssertUntouched(outside);
    }

    /// <summary>A quarantine or state folder which is a junction is not used: nothing is moved or deleted outside.</summary>
    /// <param name="linked">Which folder of the installation is the junction.</param>
    [TestCase("quarantine")]
    [TestCase("state")]
    public void LinkedQuarantineIsRefused(string linked)
    {
        using var install = new TempInstall([("version.dll", "MZ"u8.ToArray())]);
        TestLinks.RequireNtfs(install);
        var outside = TestLinks.CreateOutsideFolder(install);
        var folder = linked == "state" ? install.Layout.StateDirectory : install.Layout.QuarantineDirectory;
        Directory.Delete(folder, recursive: true);
        TestLinks.CreateJunction(folder, outside);
        var finding = Finding("version.dll", ExtraFileReason.BlockedPattern);
        var entry = new QuarantineEntry(SomeId, "x", ExtraFileReason.Unknown, TestClock.Now, 0);

        Assert.That(
            async () => await this.IsolateAsync(install, finding).ConfigureAwait(false),
            Throws.InstanceOf<IOException>());
        Assert.That(async () => await this.ListAsync(install).ConfigureAwait(false), Throws.InstanceOf<IOException>());
        Assert.That(async () => await this.DeleteAsync(install, entry).ConfigureAwait(false), Throws.InstanceOf<IOException>());
        Assert.That(File.Exists(install.GamePath("version.dll")), Is.True);
        TestLinks.AssertUntouched(outside);
    }

    /// <summary>An entry folder which is a junction is not listed, and deleting it removes the link only.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task LinkedEntryIsDeletedAsALinkAsync()
    {
        using var install = new TempInstall();
        TestLinks.RequireNtfs(install);
        var outside = TestLinks.CreateOutsideFolder(install);
        var link = Path.Combine(install.Layout.QuarantineDirectory, SomeId);
        TestLinks.CreateJunction(link, outside);

        Assert.That(await this.ListAsync(install).ConfigureAwait(false), Is.Empty);
        await this.DeleteAsync(install, new QuarantineEntry(SomeId, "x", ExtraFileReason.Unknown, TestClock.Now, 0))
            .ConfigureAwait(false);

        Assert.That(Path.Exists(link), Is.False);
        TestLinks.AssertUntouched(outside);
    }

    /// <summary>A path which leads through a junction is refused.</summary>
    /// <param name="reason">The reason of the finding.</param>
    /// <returns>The task.</returns>
    [TestCase(ExtraFileReason.BlockedPattern)]
    [TestCase(ExtraFileReason.ReparsePoint)]
    public async Task PathThroughALinkIsRefusedAsync(ExtraFileReason reason)
    {
        using var install = new TempInstall();
        TestLinks.RequireNtfs(install);
        var outside = TestLinks.CreateOutsideFolder(install);
        TestLinks.CreateJunction(install.GamePath("linked"), outside);

        Assert.That(
            async () => await this.IsolateAsync(install, Finding("linked/keep.dll", reason)).ConfigureAwait(false),
            Throws.InstanceOf<IOException>());
        TestLinks.AssertUntouched(outside);
        Assert.That(await this.ListAsync(install).ConfigureAwait(false), Is.Empty);
    }

    /// <summary>A path which does not stay inside of the game folder is refused.</summary>
    /// <param name="path">The path.</param>
    /// <param name="reason">The reason of the finding.</param>
    [TestCase("../state/launcher-state.json", ExtraFileReason.Unknown)]
    [TestCase("sub/../../file", ExtraFileReason.Unknown)]
    [TestCase(@"..\file", ExtraFileReason.Unknown)]
    [TestCase("/file", ExtraFileReason.Unknown)]
    [TestCase("C:/Windows/win.ini", ExtraFileReason.Unknown)]
    [TestCase("sub//file", ExtraFileReason.Unknown)]
    [TestCase("", ExtraFileReason.Unknown)]
    [TestCase("file:stream", ExtraFileReason.Unknown)]
    [TestCase("file", ExtraFileReason.AlternateDataStream)]
    [TestCase("file:", ExtraFileReason.AlternateDataStream)]
    [TestCase(@"file:..\other", ExtraFileReason.AlternateDataStream)]
    public void PathOutsideOfTheGameIsRefused(string path, ExtraFileReason reason)
    {
        using var install = new TempInstall([("file", [1])]);

        Assert.That(
            async () => await this.IsolateAsync(install, Finding(path, reason)).ConfigureAwait(false),
            Throws.InstanceOf<ArgumentException>());
        Assert.That(File.Exists(install.GamePath("file")), Is.True);
    }

    /// <summary>A finding which does not describe the disk anymore is refused and leaves no entry.</summary>
    /// <param name="path">The path.</param>
    /// <param name="reason">The reason of the finding.</param>
    [TestCase("Data", ExtraFileReason.ReparsePoint)]
    [TestCase(".", ExtraFileReason.Unknown)]
    [TestCase("gone.dll", ExtraFileReason.BlockedPattern)]
    [TestCase("Data/file:gone", ExtraFileReason.AlternateDataStream)]
    public void OutdatedFindingIsRefused(string path, ExtraFileReason reason)
    {
        using var install = new TempInstall([("Data/file", [1])]);

        Assert.That(
            async () => await this.IsolateAsync(install, Finding(path, reason)).ConfigureAwait(false),
            Throws.InstanceOf<IOException>());
        Assert.That(File.Exists(install.GamePath("Data/file")), Is.True);
        Assert.That(Directory.GetFileSystemEntries(install.Layout.QuarantineDirectory), Is.Empty);
    }

    /// <summary>A file which another program keeps locked stays, and no entry is left.</summary>
    [Test]
    public void LockedFileLeavesNoEntry()
    {
        using var install = new TempInstall([("locked.dll", [1])]);
        using var holder = new FileStream(install.GamePath("locked.dll"), FileMode.Open, FileAccess.Read, FileShare.Read);

        Assert.That(
            async () => await this.IsolateAsync(install, Finding("locked.dll", ExtraFileReason.BlockedPattern)).ConfigureAwait(false),
            Throws.InstanceOf<IOException>());
        Assert.That(File.Exists(install.GamePath("locked.dll")), Is.True);
        Assert.That(Directory.GetFileSystemEntries(install.Layout.QuarantineDirectory), Is.Empty);
    }

    /// <summary>Damaged and foreign folders are not listed; an id which is a path is never deleted.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task OnlyValidEntriesAreUsedAsync()
    {
        using var install = new TempInstall([("a.txt", [1])]);
        var entry = await this.IsolateAsync(install, Finding("a.txt", ExtraFileReason.Unknown)).ConfigureAwait(false);
        var damaged = Path.Combine(install.Layout.QuarantineDirectory, "20261201T000000-damage");
        Directory.CreateDirectory(damaged);
        await File.WriteAllTextAsync(Path.Combine(damaged, "entry.json"), "{ \"id\": null }").ConfigureAwait(false);
        var copied = Path.Combine(install.Layout.QuarantineDirectory, "20261201T000000-copied");
        Directory.CreateDirectory(copied);
        File.Copy(DocumentPath(install, entry), Path.Combine(copied, "entry.json"));
        Directory.CreateDirectory(Path.Combine(install.Layout.QuarantineDirectory, "foreign"));

        Assert.That(await this.ListAsync(install).ConfigureAwait(false), Is.EqualTo(new[] { entry }));
        Assert.That(
            async () => await this.DeleteAsync(install, entry with { Id = @"..\..\game" }).ConfigureAwait(false),
            Throws.InstanceOf<ArgumentException>());
        Assert.That(Directory.Exists(install.Layout.GameDirectory), Is.True);
    }

    /// <summary>Isolating every finding in order leaves nothing for a new inspection.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task InspectionFindingsCanAllBeIsolatedAsync()
    {
        var builder = new ManifestBuilder();
        using var install = new TempInstall(builder.Files.Select(file => (file.Path, file.Content.ToArray())));
        TestLinks.RequireNtfs(install);
        var outside = TestLinks.CreateOutsideFolder(install);
        install.WriteGameFile("version.dll", "MZ"u8.ToArray());
        install.WriteGameFile("Data/World1/extra.ozj", [1]);
        install.WriteGameFile("Main.exe.local/winmm.dll", "MZ"u8.ToArray());
        await File.WriteAllTextAsync(install.GamePath("Main.exe") + ":x", "x").ConfigureAwait(false);
        await File.WriteAllTextAsync(install.GamePath("version.dll") + ":y", "y").ConfigureAwait(false);
        await File.WriteAllTextAsync(install.GamePath("Main.exe.local") + ":z", "z").ConfigureAwait(false);
        TestLinks.CreateJunction(install.GamePath("Data/linked"), outside);
        var inspector = new ExtraFileInspector();
        var manifest = builder.BuildVerified();
        var findings = await inspector.InspectAsync(install.Layout, manifest, CancellationToken.None).ConfigureAwait(false);

        foreach (var finding in findings)
        {
            await this.IsolateAsync(install, finding).ConfigureAwait(false);
        }

        Assert.That(findings, Has.Count.EqualTo(7));
        Assert.That(await this.ListAsync(install).ConfigureAwait(false), Has.Count.EqualTo(findings.Count));
        Assert.That(
            await inspector.InspectAsync(install.Layout, manifest, CancellationToken.None).ConfigureAwait(false),
            Is.Empty);
        TestLinks.AssertUntouched(outside);
    }

    private static ExtraFileFinding Finding(string path, ExtraFileReason reason) => new(path, ExtraFileAction.Block, reason);

    private static string ContentPath(TempInstall install, QuarantineEntry entry)
        => Path.Combine(install.Layout.QuarantineDirectory, entry.Id, "content");

    private static string DocumentPath(TempInstall install, QuarantineEntry entry)
        => Path.Combine(install.Layout.QuarantineDirectory, entry.Id, "entry.json");

    private async Task<QuarantineEntry> IsolateAsync(TempInstall install, ExtraFileFinding finding)
        => await this._quarantine.IsolateAsync(install.Layout, finding, CancellationToken.None).ConfigureAwait(false);

    private async Task<IReadOnlyList<QuarantineEntry>> ListAsync(TempInstall install)
        => await this._quarantine.ListAsync(install.Layout, CancellationToken.None).ConfigureAwait(false);

    private async Task DeleteAsync(TempInstall install, QuarantineEntry entry)
        => await this._quarantine.DeleteAsync(install.Layout, entry, CancellationToken.None).ConfigureAwait(false);
}
