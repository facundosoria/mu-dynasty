// <copyright file="ManifestBuilder.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

using System.Security.Cryptography;
using System.Text.Json.Nodes;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Manifest;
using ZstdSharp;

/// <summary>
/// Builds manifests with their packs. A new builder describes a valid manifest with an entry executable,
/// a library and a data file; every field can be changed or broken afterwards.
/// </summary>
public sealed class ManifestBuilder
{
    /// <summary>The sequence of a new builder.</summary>
    public const long DefaultSequence = 20;

    /// <summary>The largest pack of the contract.</summary>
    public const int MaxPackBytes = 24 * 1024 * 1024;

    private const int ZstdLevel = 19;

    private readonly List<ManifestBuilderFile> _files = [];
    private readonly List<Action<JsonObject>> _mutations = [];

    /// <summary>Initializes a new instance of the <see cref="ManifestBuilder"/> class.</summary>
    public ManifestBuilder()
    {
        this.AddFile("Main.exe", "MZ test entry point"u8.ToArray(), FileKind.Executable)
            .AddFile("MUnique.Client.Library.dll", "MZ test library"u8.ToArray(), FileKind.Executable)
            .AddFile("Data/Local/Item.bmd", "test item table"u8.ToArray(), FileKind.Critical);
    }

    /// <summary>Gets or sets the channel name.</summary>
    public string Channel { get; set; } = "stable";

    /// <summary>Gets or sets the client version.</summary>
    public string Version { get; set; } = "1.0.0";

    /// <summary>Gets or sets the sequence.</summary>
    public long Sequence { get; set; } = DefaultSequence;

    /// <summary>Gets or sets the publication time.</summary>
    public DateTimeOffset PublishedAt { get; set; } = TestClock.Now.AddHours(-1);

    /// <summary>Gets or sets the expiration time.</summary>
    public DateTimeOffset ExpiresAt { get; set; } = TestClock.Now.AddDays(90);

    /// <summary>Gets or sets the minimum launcher version.</summary>
    public string MinLauncherVersion { get; set; } = "0.1.0";

    /// <summary>Gets the mirrors of the packs, for example the packs folder of a <see cref="FakeCdnServer"/>.</summary>
    public IList<string> BaseUrls { get; } = ["https://mu-dynasty.invalid/packs/"];

    /// <summary>Gets the files.</summary>
    public IReadOnlyList<ManifestBuilderFile> Files => this._files;

    /// <summary>Gets or sets the launcher block; <see langword="null"/> omits it.</summary>
    public JsonObject? Launcher { get; set; }

    /// <summary>Adds the launcher block.</summary>
    /// <param name="version">The launcher version.</param>
    /// <param name="feed">The update feed.</param>
    /// <param name="packageSha256">The package hash.</param>
    /// <returns>This builder.</returns>
    public ManifestBuilder WithLauncher(
        string version = "0.2.0",
        string feed = "https://github.invalid/mu-dynasty/launcher/",
        string? packageSha256 = null)
    {
        this.Launcher = new JsonObject
        {
            ["version"] = version,
            ["feed"] = feed,
            ["packageSha256"] = packageSha256 ?? Hash("test launcher package"u8),
        };
        return this;
    }

    /// <summary>Adds a file, or replaces the file with the same path.</summary>
    /// <param name="path">The manifest path.</param>
    /// <param name="content">The file bytes.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="encoding">How the file is stored.</param>
    /// <returns>This builder.</returns>
    public ManifestBuilder AddFile(string path, byte[] content, FileKind kind = FileKind.Data, ObjectEncoding encoding = ObjectEncoding.Identity)
    {
        var file = new ManifestBuilderFile(path, content, kind, encoding);
        var index = this._files.FindIndex(existing => existing.Path == path);
        if (index < 0)
        {
            this._files.Add(file);
        }
        else
        {
            this._files[index] = file;
        }

        return this;
    }

    /// <summary>Removes a file.</summary>
    /// <param name="path">The manifest path.</param>
    /// <returns>This builder.</returns>
    public ManifestBuilder RemoveFile(string path)
    {
        this._files.RemoveAll(file => file.Path == path);
        return this;
    }

    /// <summary>Removes every file.</summary>
    /// <returns>This builder.</returns>
    public ManifestBuilder ClearFiles()
    {
        this._files.Clear();
        return this;
    }

    /// <summary>Changes the document after it is generated, to break any field.</summary>
    /// <param name="mutation">The change.</param>
    /// <returns>This builder.</returns>
    public ManifestBuilder Mutate(Action<JsonObject> mutation)
    {
        this._mutations.Add(mutation);
        return this;
    }

    /// <summary>
    /// Packs the files in order. Files with identical stored bytes share one range, and a pack is closed
    /// before it would exceed <see cref="MaxPackBytes"/>.
    /// </summary>
    /// <returns>The packs and file entries.</returns>
    public BuiltPacks BuildPacks()
    {
        var packs = new List<MemoryStream>();
        var ranges = new Dictionary<string, (int Pack, long Offset)>(StringComparer.Ordinal);
        var entries = new List<(JsonObject File, int Pack)>();
        foreach (var file in this._files)
        {
            var packed = Pack(file);
            var packedHash = Hash(packed);
            var contentHash = Hash(file.Content.Span);
            var key = $"{file.Encoding}/{contentHash}/{packedHash}";
            if (!ranges.TryGetValue(key, out var range))
            {
                if (packs.Count == 0 || packs[^1].Length + packed.Length > MaxPackBytes)
                {
                    packs.Add(new MemoryStream());
                }

                range = (packs.Count - 1, packs[^1].Length);
                packs[^1].Write(packed);
                ranges.Add(key, range);
            }

            var entry = new JsonObject
            {
                ["path"] = file.Path,
                ["size"] = file.Content.Length,
                ["sha256"] = contentHash,
                ["kind"] = file.Kind.ToString().ToLowerInvariant(),
                ["object"] = new JsonObject
                {
                    ["pack"] = string.Empty,
                    ["offset"] = range.Offset,
                    ["packedSize"] = packed.Length,
                    ["packedSha256"] = packedHash,
                    ["encoding"] = file.Encoding == ObjectEncoding.Zstd ? "zstd" : "identity",
                },
            };
            entries.Add((entry, range.Pack));
        }

        var built = packs.Select(stream => stream.ToArray()).Select(bytes => KeyValuePair.Create(Hash(bytes), bytes)).ToList();
        foreach (var (file, pack) in entries)
        {
            file["object"]!["pack"] = built[pack].Key;
        }

        return new BuiltPacks(built, [.. entries.Select(entry => entry.File)]);
    }

    /// <summary>Builds the document.</summary>
    /// <returns>The JSON object.</returns>
    public JsonObject BuildDocument()
    {
        var packs = this.BuildPacks();
        var document = new JsonObject
        {
            ["schema"] = 1,
            ["product"] = "mu-dynasty-client",
            ["channel"] = this.Channel,
            ["version"] = this.Version,
            ["sequence"] = this.Sequence,
            ["publishedAt"] = TestClock.Format(this.PublishedAt),
            ["expiresAt"] = TestClock.Format(this.ExpiresAt),
            ["minLauncherVersion"] = this.MinLauncherVersion,
            ["server"] = new JsonObject { ["host"] = "play.mu-dynasty.invalid", ["port"] = 44405 },
            ["client"] = new JsonObject { ["entry"] = "Main.exe", ["userFolderName"] = "MU Dynasty", ["protocolVersion"] = "30405" },
            ["baseUrls"] = new JsonArray([.. this.BaseUrls.Select(url => (JsonNode)url)]),
            ["packs"] = new JsonArray([.. packs.Packs.Select(pack => (JsonNode)new JsonObject { ["sha256"] = pack.Key, ["size"] = pack.Value.Length })]),
            ["files"] = new JsonArray([.. packs.Files]),
            ["integrity"] = new JsonObject
            {
                ["allowedExtraFiles"] = new JsonArray("screenshots/**", "*.log"),
                ["blockedExtraPatterns"] = new JsonArray("**/*.dll", "**/*.exe", "**/*.asi"),
                ["quarantineExtraPatterns"] = new JsonArray("Data/**"),
                ["processBlocklist"] = new JsonArray(
                    new JsonObject { ["image"] = "cheatengine-x86_64.exe" },
                    new JsonObject { ["windowTitle"] = "Cheat Engine" }),
                ["fullCheckIntervalDays"] = 7,
            },
        };
        if (this.Launcher is not null)
        {
            document["launcher"] = this.Launcher.DeepClone();
        }

        this._mutations.ForEach(mutation => mutation(document));
        return document;
    }

    /// <summary>Builds the payload bytes, laid out like the publisher does.</summary>
    /// <returns>UTF-8 JSON.</returns>
    public byte[] BuildPayload() => TestJson.Serialize(this.BuildDocument(), "\n");

    /// <summary>Builds a signed envelope.</summary>
    /// <param name="signers">The signing keys; <see cref="TestKeys.PubStable"/> and <see cref="TestKeys.Exec"/> if none are given.</param>
    /// <returns>The envelope.</returns>
    public byte[] BuildEnvelope(params TestKey[] signers)
    {
        ArgumentNullException.ThrowIfNull(signers);
        return TestSigner.CreateEnvelope(
            this.BuildPayload(),
            TestSigningDomain.Manifest,
            signers.Length > 0 ? signers : [TestKeys.PubStable, TestKeys.Exec]);
    }

    /// <summary>Builds the envelope and reads it with the real reader and a default keys document.</summary>
    /// <returns>The verified manifest, as of <see cref="TestClock.Now"/>.</returns>
    public VerifiedManifest BuildVerified()
    {
        var channel = this.Channel == "test" ? ManifestChannel.Test : ManifestChannel.Stable;
        var signers = channel == ManifestChannel.Test ? new[] { TestKeys.PubTest, TestKeys.Exec } : [TestKeys.PubStable, TestKeys.Exec];
        return ManifestReaderFactory.Create(TestKeys.RootRing, new LauncherLimits()).Read(
            this.BuildEnvelope(signers),
            new ManifestReadOptions(channel, 0, TestClock.Now, TestClock.Tolerance),
            new KeysBuilder().BuildVerified());
    }

    private static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private static byte[] Pack(ManifestBuilderFile file)
    {
        if (file.Encoding == ObjectEncoding.Identity)
        {
            return file.Content.ToArray();
        }

        using var compressor = new Compressor(ZstdLevel);
        return compressor.Wrap(file.Content.Span).ToArray();
    }
}
