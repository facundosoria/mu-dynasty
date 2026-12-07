// <copyright file="StorageTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Storage;

using Microsoft.Extensions.Logging.Abstractions;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks the local index and the launcher state.</summary>
[TestFixture]
public sealed class StorageTests : IDisposable
{
    private static readonly string Hash = new('a', 64);

    private TempInstall _install = null!;

    /// <summary>Creates the folders.</summary>
    [SetUp]
    public void SetUp() => this._install = new TempInstall();

    /// <summary>Removes the folders.</summary>
    [TearDown]
    public void Dispose() => this._install.Dispose();

    /// <summary>A saved index is loaded with all values.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task IndexRoundTripsAsync()
    {
        var store = this.IndexStore();
        var index = SampleIndex(7);

        await store.SaveAsync(index, CancellationToken.None).ConfigureAwait(false);
        var loaded = await store.LoadAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.That(loaded, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(loaded!.Sequence, Is.EqualTo(7));
            Assert.That(loaded.Version, Is.EqualTo("1.2.3"));
            Assert.That(loaded.ManifestPayloadSha256, Is.EqualTo(index.ManifestPayloadSha256));
            Assert.That(loaded.Files, Is.EquivalentTo(index.Files));
            Assert.That(loaded.Files.ContainsKey(ManifestPath.Create("data/ñandú.bmd")), Is.True);
        });
    }

    /// <summary>A missing index is no index.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task MissingIndexIsNullAsync() => Assert.That(await this.IndexStore().LoadAsync(CancellationToken.None).ConfigureAwait(false), Is.Null);

    /// <summary>An unreadable index is no index, which calls for a full scan.</summary>
    /// <param name="content">The file content; HASH stands for a valid hash.</param>
    /// <returns>The task.</returns>
    [TestCase("")]
    [TestCase("not json")]
    [TestCase("null")]
    [TestCase("{}")]
    [TestCase("{\"sequence\":1,\"version\":null,\"manifestPayloadSha256\":\"HASH\",\"files\":[]}")]
    [TestCase("{\"sequence\":1,\"version\":\"1\",\"manifestPayloadSha256\":\"zz\",\"files\":[]}")]
    [TestCase("{\"sequence\":1,\"version\":\"1\",\"manifestPayloadSha256\":\"HASH\",\"files\":[null]}")]
    [TestCase("{\"sequence\":1,\"version\":\"1\",\"manifestPayloadSha256\":\"HASH\",\"files\":[{\"path\":\"../x\",\"size\":1,\"lastWriteTimeUtc\":\"2026-01-01T00:00:00Z\",\"sha256\":\"HASH\"}]}")]
    [TestCase("{\"sequence\":1,\"version\":\"1\",\"manifestPayloadSha256\":\"HASH\",\"files\":[{\"path\":\"a\",\"size\":1,\"lastWriteTimeUtc\":\"2026-01-01T00:00:00Z\",\"sha256\":\"HASH\"},{\"path\":\"A\",\"size\":1,\"lastWriteTimeUtc\":\"2026-01-01T00:00:00Z\",\"sha256\":\"HASH\"}]}")]
    public async Task CorruptIndexIsNullAsync(string content)
    {
        await File.WriteAllTextAsync(this._install.Layout.IndexPath, content.Replace("HASH", Hash, StringComparison.Ordinal)).ConfigureAwait(false);

        Assert.That(await this.IndexStore().LoadAsync(CancellationToken.None).ConfigureAwait(false), Is.Null);
    }

    /// <summary>Saving replaces the file as a whole and leaves no temporary file, also after an earlier interruption.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SaveReplacesTheFileAsync()
    {
        var store = this.IndexStore();
        await store.SaveAsync(SampleIndex(1), CancellationToken.None).ConfigureAwait(false);
        await File.WriteAllTextAsync(this._install.Layout.IndexPath + ".tmp", "half written by a run which was cut off, and much longer than needed").ConfigureAwait(false);

        await store.SaveAsync(SampleIndex(2), CancellationToken.None).ConfigureAwait(false);

        Assert.That((await store.LoadAsync(CancellationToken.None).ConfigureAwait(false))!.Sequence, Is.EqualTo(2));
        Assert.That(File.Exists(this._install.Layout.IndexPath + ".tmp"), Is.False);
    }

    /// <summary>A save which does not finish keeps the old content.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task InterruptedSaveKeepsTheOldFileAsync()
    {
        var store = this.IndexStore();
        await store.SaveAsync(SampleIndex(1), CancellationToken.None).ConfigureAwait(false);

        Assert.That(
            async () => await store.SaveAsync(SampleIndex(2), new CancellationToken(canceled: true)).ConfigureAwait(false),
            Throws.InstanceOf<OperationCanceledException>());

        Assert.That((await store.LoadAsync(CancellationToken.None).ConfigureAwait(false))!.Sequence, Is.EqualTo(1));
    }

    /// <summary>A saved state is loaded with all values.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StateRoundTripsAsync()
    {
        var store = this.StateStore();
        var state = new LauncherState(12, TestClock.Now, true, 3);

        await store.SaveAsync(state, CancellationToken.None).ConfigureAwait(false);

        Assert.That(await store.LoadAsync(CancellationToken.None).ConfigureAwait(false), Is.EqualTo(state));
    }

    /// <summary>Without a file the default state is used.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task MissingStateIsTheDefaultAsync()
        => Assert.That(await this.StateStore().LoadAsync(CancellationToken.None).ConfigureAwait(false), Is.EqualTo(new LauncherState(0, null, false, 0)));

    /// <summary>A lost state asks for a full check.</summary>
    /// <param name="content">The file content.</param>
    /// <returns>The task.</returns>
    [TestCase("")]
    [TestCase("{\"lastSequence\":")]
    [TestCase("null")]
    [TestCase("{}")]
    [TestCase("{\"lastSequence\":-1,\"lastFullCheck\":null,\"fullCheckRequested\":false,\"lastKeysVersion\":0}")]
    [TestCase("{\"lastSequence\":1,\"lastFullCheck\":null,\"fullCheckRequested\":false,\"lastKeysVersion\":-1}")]
    public async Task CorruptStateRequestsAFullCheckAsync(string content)
    {
        await File.WriteAllTextAsync(this._install.Layout.StatePath, content).ConfigureAwait(false);

        Assert.That(await this.StateStore().LoadAsync(CancellationToken.None).ConfigureAwait(false), Is.EqualTo(new LauncherState(0, null, true, 0)));
    }

    /// <summary>The state is not written through a junction.</summary>
    [Test]
    public void StateIsNotWrittenThroughAJunction()
    {
        var outside = Path.Combine(this._install.Root, "outside");
        Directory.Delete(this._install.Layout.StateDirectory, recursive: true);
        Junction.Create(this._install.Layout.StateDirectory, outside);

        Assert.That(
            async () => await this.StateStore().SaveAsync(new LauncherState(1, null, false, 1), CancellationToken.None).ConfigureAwait(false),
            Throws.InstanceOf<UnsafePathException>());
        Assert.That(Directory.EnumerateFileSystemEntries(outside), Is.Empty);
    }

    /// <summary>A path outside the installation is refused.</summary>
    /// <param name="relative">A path relative to the install root.</param>
    [TestCase("..")]
    [TestCase("../elsewhere/file")]
    [TestCase(".")]
    public void PathsOutsideTheRootAreRefused(string relative)
        => Assert.That(
            () => SafePath.Ensure(this._install.Layout.Root, Path.Combine(this._install.Layout.Root, relative)),
            Throws.InstanceOf<UnsafePathException>());

    /// <summary>Deleting a folder removes a junction inside it without touching its target.</summary>
    [Test]
    public void DeleteTreeDoesNotFollowJunctions()
    {
        var outside = Path.Combine(this._install.Root, "outside");
        var tree = Path.Combine(this._install.Layout.BackupDirectory, "1");
        Junction.Create(Path.Combine(tree, "link"), outside);
        File.WriteAllText(Path.Combine(outside, "precious.txt"), "keep");
        File.WriteAllText(Path.Combine(tree, "readonly.txt"), "old");
        File.SetAttributes(Path.Combine(tree, "readonly.txt"), FileAttributes.ReadOnly);

        SafePath.DeleteTree(this._install.Layout.Root, tree);

        Assert.That(Directory.Exists(tree), Is.False);
        Assert.That(File.Exists(Path.Combine(outside, "precious.txt")), Is.True);
    }

    private static LocalIndex SampleIndex(long sequence)
    {
        var hash = Sha256Hash.Parse(Hash);
        var written = new DateTime(2026, 5, 4, 3, 2, 1, DateTimeKind.Utc).AddTicks(1234567);
        return new LocalIndex(sequence, "1.2.3", hash, new Dictionary<ManifestPath, LocalFileRecord>
        {
            [ManifestPath.Create("Main.exe")] = new LocalFileRecord(10, written, hash),
            [ManifestPath.Create("Data/Ñandú.bmd")] = new LocalFileRecord(0, written, hash),
        });
    }

    private JsonLocalIndexStore IndexStore() => new(this._install.Layout, NullLogger<JsonLocalIndexStore>.Instance);

    private JsonLauncherStateStore StateStore() => new(this._install.Layout, NullLogger<JsonLauncherStateStore>.Instance);
}
