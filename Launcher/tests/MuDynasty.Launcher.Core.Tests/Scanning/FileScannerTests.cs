// <copyright file="FileScannerTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Scanning;

using Microsoft.Extensions.Logging.Abstractions;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Scanning;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.Core.Tests.Storage;
using MuDynasty.Launcher.Core.Tests.Transfer;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks the quick and the full verification.</summary>
[TestFixture]
public sealed class FileScannerTests : IDisposable
{
    private static readonly (string Path, FileKind Kind, string Content)[] Files =
    [
        ("Main.exe", FileKind.Executable, "MZ entry"),
        ("Data/rules.bmd", FileKind.Critical, "rules 1"),
        ("Data/art/tree.ozj", FileKind.Data, "tree art"),
        ("readme.txt", FileKind.Data, "hello"),
    ];

    private TempInstall _install = null!;
    private VerifiedManifest _manifest = null!;
    private CountingHasher _hasher = null!;

    /// <summary>Installs the files of a manifest.</summary>
    [SetUp]
    public void SetUp()
    {
        this._install = new TempInstall(Files.Select(file => (file.Path, TestContent.Text(file.Content))));
        var builder = new ManifestBuilder().ClearFiles();
        foreach (var (path, kind, content) in Files)
        {
            builder.AddFile(path, TestContent.Text(content), kind);
        }

        this._manifest = builder.BuildVerified();
        this._hasher = new CountingHasher();
    }

    /// <summary>Removes the folders.</summary>
    [TearDown]
    public void Dispose() => this._install.Dispose();

    /// <summary>An installed version is found complete, with records for the index.</summary>
    /// <param name="mode">The mode.</param>
    /// <returns>The task.</returns>
    [TestCase(ScanMode.Quick)]
    [TestCase(ScanMode.Full)]
    public async Task InstalledFilesAreOkAsync(ScanMode mode)
    {
        var report = await this.ScanAsync(null, mode).ConfigureAwait(false);

        Assert.That(report.AllOk, Is.True);
        Assert.That(report.Mode, Is.EqualTo(mode));
        Assert.That(report.Findings.Select(finding => finding.File), Is.EqualTo(this._manifest.Manifest.Files));
        Assert.That(report.Observed, Has.Count.EqualTo(Files.Length));
        var record = report.Observed[ManifestPath.Create("readme.txt")];
        Assert.That(record.Size, Is.EqualTo(5));
        Assert.That(record.LastWriteTimeUtc, Is.EqualTo(File.GetLastWriteTimeUtc(this._install.GamePath("readme.txt"))));
        Assert.That(record.Sha256, Is.EqualTo(this._manifest.Manifest.FilesByPath[ManifestPath.Create("readme.txt")].Sha256));
    }

    /// <summary>Without an index the quick scan hashes everything.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task WithoutAnIndexEverythingIsHashedAsync()
    {
        await this.ScanAsync(null, ScanMode.Quick).ConfigureAwait(false);

        Assert.That(this._hasher.Hashed, Has.Count.EqualTo(Files.Length));
    }

    /// <summary>With an index the quick scan hashes only code and critical files.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task QuickScanTrustsUnchangedDataAsync()
    {
        var index = await this.IndexAsync().ConfigureAwait(false);

        var report = await this.ScanAsync(index, ScanMode.Quick).ConfigureAwait(false);

        Assert.That(report.AllOk, Is.True);
        Assert.That(this._hasher.Hashed, Is.EquivalentTo(new[] { "Main.exe", "rules.bmd" }));
    }

    /// <summary>A full scan hashes everything even with an index.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FullScanHashesEverythingAsync()
    {
        await this.ScanAsync(await this.IndexAsync().ConfigureAwait(false), ScanMode.Full).ConfigureAwait(false);

        Assert.That(this._hasher.Hashed, Has.Count.EqualTo(Files.Length));
    }

    /// <summary>Changed code and critical files are found even with the old size and date.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The task.</returns>
    [TestCase("Main.exe")]
    [TestCase("Data/rules.bmd")]
    public async Task QuickScanDetectsChangedCodeWithRestoredDateAsync(string path)
    {
        var index = await this.IndexAsync().ConfigureAwait(false);
        this.ChangeKeepingSizeAndDate(path);

        var report = await this.ScanAsync(index, ScanMode.Quick).ConfigureAwait(false);

        Assert.That(State(report, path), Is.EqualTo(FileState.Modified));
        Assert.That(report.Observed.ContainsKey(ManifestPath.Create(path)), Is.False);
    }

    /// <summary>The limit of the quick scan: data with the old size and date passes, the full scan finds it.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task OnlyAFullScanDetectsHiddenDataChangesAsync()
    {
        var index = await this.IndexAsync().ConfigureAwait(false);
        this.ChangeKeepingSizeAndDate("readme.txt");

        var quick = await this.ScanAsync(index, ScanMode.Quick).ConfigureAwait(false);
        var full = await this.ScanAsync(index, ScanMode.Full).ConfigureAwait(false);

        Assert.That(State(quick, "readme.txt"), Is.EqualTo(FileState.Ok));
        Assert.That(State(full, "readme.txt"), Is.EqualTo(FileState.Modified));
    }

    /// <summary>A data file with a new date is hashed.</summary>
    /// <param name="content">The new content, of the same size.</param>
    /// <param name="expected">The state.</param>
    /// <returns>The task.</returns>
    [TestCase("hello", FileState.Ok)]
    [TestCase("HELLO", FileState.Modified)]
    public async Task QuickScanHashesDataWithANewDateAsync(string content, FileState expected)
    {
        var index = await this.IndexAsync().ConfigureAwait(false);
        this._install.WriteGameFile("readme.txt", TestContent.Text(content));
        File.SetLastWriteTimeUtc(this._install.GamePath("readme.txt"), new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        var report = await this.ScanAsync(index, ScanMode.Quick).ConfigureAwait(false);

        Assert.That(State(report, "readme.txt"), Is.EqualTo(expected));
        Assert.That(this._hasher.Hashed, Does.Contain("readme.txt"));
    }

    /// <summary>An index record of another content is not trusted.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RecordsOfAnOtherContentAreNotTrustedAsync()
    {
        var index = await this.IndexAsync().ConfigureAwait(false);
        var path = ManifestPath.Create("readme.txt");
        var files = new Dictionary<ManifestPath, LocalFileRecord>(index.Files);
        files[path] = files[path] with { Sha256 = default };

        await this.ScanAsync(index with { Files = files }, ScanMode.Quick).ConfigureAwait(false);

        Assert.That(this._hasher.Hashed, Does.Contain("readme.txt"));
    }

    /// <summary>Missing files and files of another size are found without hashing.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FindsMissingAndResizedFilesAsync()
    {
        File.Delete(this._install.GamePath("Data/art/tree.ozj"));
        this._install.WriteGameFile("readme.txt", TestContent.Text("longer than before"));

        var report = await this.ScanAsync(null, ScanMode.Full).ConfigureAwait(false);

        Assert.That(State(report, "Data/art/tree.ozj"), Is.EqualTo(FileState.Missing));
        Assert.That(State(report, "readme.txt"), Is.EqualTo(FileState.Modified));
        Assert.That(this._hasher.Hashed, Has.Count.EqualTo(2));
    }

    /// <summary>Extra files are none of the business of the scanner.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task IgnoresExtraFilesAsync()
    {
        this._install.WriteGameFile("hack.dll", TestContent.Text("x"));

        Assert.That((await this.ScanAsync(null, ScanMode.Full).ConfigureAwait(false)).Findings, Has.Count.EqualTo(Files.Length));
    }

    /// <summary>A file which cannot be read is not accepted.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task LockedFilesCountAsModifiedAsync()
    {
        using var locked = new FileStream(this._install.GamePath("Main.exe"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var report = await this.ScanAsync(null, ScanMode.Full).ConfigureAwait(false);

        Assert.That(State(report, "Main.exe"), Is.EqualTo(FileState.Modified));
    }

    /// <summary>A file behind a junction is not accepted, even with the right content.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FilesBehindAJunctionCountAsModifiedAsync()
    {
        var outside = Path.Combine(this._install.Root, "outside");
        Directory.Move(this._install.GamePath("Data/art"), outside);
        Junction.Create(this._install.GamePath("Data/art"), outside);

        var report = await this.ScanAsync(null, ScanMode.Full).ConfigureAwait(false);

        Assert.That(State(report, "Data/art/tree.ozj"), Is.EqualTo(FileState.Modified));
    }

    /// <summary>The progress ends with all files and bytes.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ReportsProgressAsync()
    {
        var progress = new ListProgress<ScanProgress>();

        await this.Scanner().ScanAsync(this._manifest, null, ScanMode.Full, progress, CancellationToken.None).ConfigureAwait(false);

        var bytes = Files.Sum(file => (long)file.Content.Length);
        Assert.That(progress.Reports[^1], Is.EqualTo(new ScanProgress(Files.Length, Files.Length, bytes, bytes)));
        Assert.That(progress.Reports.Select(report => report.FilesDone), Is.Ordered);
    }

    /// <summary>A cancelled scan stops.</summary>
    [Test]
    public void CanBeCancelled()
        => Assert.That(
            async () => await this.Scanner().ScanAsync(this._manifest, null, ScanMode.Full, null, new CancellationToken(true)).ConfigureAwait(false),
            Throws.InstanceOf<OperationCanceledException>());

    private static FileState State(ScanReport report, string path)
        => report.Findings.Single(finding => finding.File.Path.Value == path).State;

    private void ChangeKeepingSizeAndDate(string path)
    {
        var fullPath = this._install.GamePath(path);
        var date = File.GetLastWriteTimeUtc(fullPath);
        var bytes = File.ReadAllBytes(fullPath);
        bytes[0] ^= 0xFF;
        File.WriteAllBytes(fullPath, bytes);
        File.SetLastWriteTimeUtc(fullPath, date);
    }

    private async Task<LocalIndex> IndexAsync()
    {
        var report = await this.ScanAsync(null, ScanMode.Full).ConfigureAwait(false);
        this._hasher.Hashed.Clear();
        return new LocalIndex(this._manifest.Manifest.Sequence, "1.0.0", this._manifest.PayloadSha256, report.Observed);
    }

    private FileScanner Scanner() => new(this._install.Layout, this._hasher, NullLogger<FileScanner>.Instance);

    private async Task<ScanReport> ScanAsync(LocalIndex? index, ScanMode mode)
        => await this.Scanner().ScanAsync(this._manifest, index, mode, null, CancellationToken.None).ConfigureAwait(false);
}
