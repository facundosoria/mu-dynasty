// <copyright file="DownloadAttackTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Attacks;

using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Tests.Transfer;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.TestKit;

/// <summary>A4 and A5: a server of the packs which lies about what it sends.</summary>
[TestFixture]
[Category("Attack")]
public class DownloadAttackTests
{
    private const string Target = "Data/target.bmd";
    private const int ContentBytes = 200 * 1024;

    private static byte[] Content { get; } = RandomBytes(ContentBytes, 1);

    /// <summary>A4: a changed byte in the stored data never reaches the staged files or the game.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A4DataWithAnotherPackedHashNeverReachesTheGameAsync()
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        var builder = engine.NewManifest().AddFile("Main.exe", "MZ"u8.ToArray(), FileKind.Executable).AddFile(Target, Content);
        var manifest = engine.Publish(builder);
        var stored = manifest.Manifest.Files.Single(file => file.Path.Value == Target).Object;
        engine.Cdn.Inject(Fault.CorruptByte(stored.Offset + 100), "packs/" + stored.Pack);

        await AssertTheDownloadFailsAsync(engine, manifest).ConfigureAwait(false);
        AssertNothingInTheGame(engine, Content);
    }

    /// <summary>A4: stored data which unpacks to more than the file stops at the size of the file.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A4ADecompressionBombStopsAtTheSizeOfTheFileAsync()
    {
        const int DeclaredSize = 100;
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        var bomb = new byte[64 * 1024 * 1024];
        var builder = engine.NewManifest().AddFile("Main.exe", "MZ"u8.ToArray(), FileKind.Executable)
            .AddFile(Target, bomb, FileKind.Data, ObjectEncoding.Zstd)
            .Mutate(document => Declare(document, DeclaredSize, Sha256Of(bomb.AsSpan(0, DeclaredSize))));
        var manifest = engine.Publish(builder);

        await AssertTheDownloadFailsAsync(engine, manifest).ConfigureAwait(false);

        var longest = Directory.GetFiles(engine.Layout.CacheDirectory, "*", SearchOption.AllDirectories)
            .Max(path => (long?)new FileInfo(path).Length) ?? 0;
        Assert.That(longest, Is.LessThan(1024 * 1024), "nothing of the expanded data stayed on disk");
        AssertNothingInTheGame(engine, bomb[..DeclaredSize]);
    }

    /// <summary>A4: stored data which unpacks to less than the file is refused, even with the hash of what it gives.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A4DataWhichUnpacksToLessThanTheFileIsRefusedAsync()
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        var builder = engine.NewManifest().AddFile("Main.exe", "MZ"u8.ToArray(), FileKind.Executable)
            .AddFile(Target, Content, FileKind.Data, ObjectEncoding.Zstd)
            .Mutate(document => Declare(document, ContentBytes + 1, Sha256Of(Content)));
        var manifest = engine.Publish(builder);

        await AssertTheDownloadFailsAsync(engine, manifest).ConfigureAwait(false);
        AssertNothingInTheGame(engine, Content);
    }

    /// <summary>A4: stored data which unpacks to another file of the same size is refused.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A4DataWhichUnpacksToAnotherFileIsRefusedAsync()
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        var builder = engine.NewManifest().AddFile("Main.exe", "MZ"u8.ToArray(), FileKind.Executable)
            .AddFile(Target, Content, FileKind.Data, ObjectEncoding.Zstd)
            .Mutate(document => Declare(document, ContentBytes, new string('a', 64)));
        var manifest = engine.Publish(builder);

        await AssertTheDownloadFailsAsync(engine, manifest).ConfigureAwait(false);
        AssertNothingInTheGame(engine, Content);
    }

    /// <summary>A5: more bytes than asked for are never written, whatever the headers announce.</summary>
    /// <param name="contentRange">The "to" and total of the header, or "none" without a length of the body.</param>
    /// <returns>The task.</returns>
    [TestCase("honest")]
    [TestCase("huge")]
    [TestCase("unknown")]
    public async Task A5ALongerBodyNeverGrowsAFileBeyondItsObjectAsync(string contentRange)
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        var (builder, manifest, pack) = TwoFiles(engine);
        engine.Cdn.Handle("packs/" + pack.Key, async context =>
        {
            var (from, to) = RangeOf(context, pack.Value.Length);
            context.Response.StatusCode = StatusCodes.Status206PartialContent;
            context.Response.Headers.ContentRange = contentRange switch
            {
                "huge" => $"bytes {from}-{long.MaxValue - 1}/{long.MaxValue}",
                "unknown" => $"bytes {from}-{to}/*",
                _ => $"bytes {from}-{to}/{pack.Value.Length}",
            };
            await context.Response.Body.WriteAsync(pack.Value.AsMemory((int)from, (int)(to - from + 1))).ConfigureAwait(false);
            await WriteJunkAsync(context, 8 * 1024 * 1024).ConfigureAwait(false);
        });
        var sizes = new SizeRecordingHasher();

        var plan = await engine.PlanAsync(manifest).ConfigureAwait(false);
        await engine.Downloader(hasher: sizes).DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        var packedSizes = manifest.Manifest.Files.ToDictionary(file => file.Object.PackedSha256 + ".part", file => file.Object.PackedSize);
        Assert.That(sizes.Parts, Is.Not.Empty);
        Assert.Multiple(() =>
        {
            foreach (var (name, length) in sizes.Parts)
            {
                Assert.That(length, Is.EqualTo(packedSizes[name]), name);
            }

            Assert.That(CacheBytes(engine), Is.LessThanOrEqualTo(builder.Files.Sum(file => file.Content.Length)));
        });
    }

    /// <summary>A5: a range which starts elsewhere, or does not say where, is not written at all.</summary>
    /// <param name="header">The lie about the range.</param>
    /// <returns>The task.</returns>
    [TestCase("bytes 1-100/100000")]
    [TestCase("bytes */100000")]
    [TestCase("items 0-100/100000")]
    [TestCase(null)]
    public async Task A5ALyingContentRangeIsRefusedAsync(string? header)
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        var (_, manifest, pack) = TwoFiles(engine);
        engine.Cdn.Handle("packs/" + pack.Key, async context =>
        {
            context.Response.StatusCode = StatusCodes.Status206PartialContent;
            if (header is not null)
            {
                context.Response.Headers.ContentRange = header;
            }

            await WriteJunkAsync(context, 1024 * 1024).ConfigureAwait(false);
        });

        await AssertTheDownloadFailsAsync(engine, manifest).ConfigureAwait(false);

        Assert.That(CacheBytes(engine), Is.Zero);
    }

    /// <summary>A5: an endless answer to a request without ranges stops at the size of the pack.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A5AnEndlessWholePackStopsAtTheSizeOfThePackAsync()
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        var (_, manifest, pack) = TwoFiles(engine);
        long largest = 0;
        engine.Cdn.Handle("packs/" + pack.Key, async context =>
        {
            context.Response.StatusCode = StatusCodes.Status200OK;
            await WriteJunkAsync(context, 64 * 1024 * 1024, () =>
            {
                var file = new FileInfo(Path.Combine(engine.Layout.PacksDirectory, pack.Key + ".part"));
                if (file.Exists)
                {
                    largest = Math.Max(largest, file.Length);
                }
            }).ConfigureAwait(false);
        });

        await AssertTheDownloadFailsAsync(engine, manifest).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(largest, Is.LessThanOrEqualTo(pack.Value.Length));
            Assert.That(CacheBytes(engine), Is.LessThanOrEqualTo(pack.Value.Length));
        });
    }

    private static (ManifestBuilder Builder, VerifiedManifest Manifest, KeyValuePair<string, byte[]> Pack) TwoFiles(EngineHarness engine)
    {
        var builder = engine.NewManifest()
            .AddFile("Main.exe", RandomBytes(ContentBytes, 2), FileKind.Executable)
            .AddFile(Target, Content);
        var manifest = engine.Publish(builder);
        return (builder, manifest, builder.BuildPacks().Packs.Single());
    }

    private static async Task AssertTheDownloadFailsAsync(EngineHarness engine, VerifiedManifest manifest)
    {
        var plan = await engine.PlanAsync(manifest).ConfigureAwait(false);
        Assert.ThrowsAsync<ObjectUnavailableException>(
            async () => await engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false));
    }

    private static void AssertNothingInTheGame(EngineHarness engine, byte[] attacked)
    {
        Assert.Multiple(() =>
        {
            Assert.That(File.Exists(engine.Install.GamePath(Target)), Is.False);
            Assert.That(File.Exists(Path.Combine(engine.Layout.StagedDirectory, Sha256Of(attacked))), Is.False);
            Assert.That(Directory.GetFiles(engine.Layout.StagedDirectory, "*.tmp"), Is.Empty);
        });
    }

    private static void Declare(JsonObject document, long size, string sha256)
    {
        var file = document["files"]!.AsArray().Single(entry => entry!["path"]!.GetValue<string>() == Target)!;
        file["size"] = size;
        file["sha256"] = sha256;
    }

    private static long CacheBytes(EngineHarness engine)
        => Directory.GetFiles(engine.Layout.CacheDirectory, "*", SearchOption.AllDirectories)
            .Sum(path => new FileInfo(path).Length);

    private static (long From, long To) RangeOf(HttpContext context, long length)
    {
        var range = context.Request.GetTypedHeaders().Range!.Ranges.Single();
        return (range.From!.Value, range.To ?? (length - 1));
    }

    private static async Task WriteJunkAsync(HttpContext context, int bytes, Action? between = null)
    {
        var junk = RandomBytes(64 * 1024, 3);
        try
        {
            for (var sent = 0; sent < bytes; sent += junk.Length)
            {
                await context.Response.Body.WriteAsync(junk, context.RequestAborted).ConfigureAwait(false);
                between?.Invoke();
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or IOException)
        {
            // The launcher hung up, which is the point.
        }
    }

    private static string Sha256Of(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private static byte[] RandomBytes(int length, int seed)
    {
        var bytes = new byte[length];
        new Random(seed).NextBytes(bytes);
        return bytes;
    }

    /// <summary>Notes how long every partial file was when the downloader checked it.</summary>
    private sealed class SizeRecordingHasher : IFileHasher
    {
        private readonly FileHasher _inner = new();

        public ConcurrentBag<(string Name, long Length)> Parts { get; } = [];

        public ValueTask<Sha256Hash> HashFileAsync(string fullPath, CancellationToken cancellationToken)
        {
            if (fullPath.EndsWith(".part", StringComparison.Ordinal))
            {
                this.Parts.Add((Path.GetFileName(fullPath), new FileInfo(fullPath).Length));
            }

            return this._inner.HashFileAsync(fullPath, cancellationToken);
        }

        public ValueTask<Sha256Hash> HashStreamAsync(Stream stream, CancellationToken cancellationToken)
            => this._inner.HashStreamAsync(stream, cancellationToken);
    }
}
