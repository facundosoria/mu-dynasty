// <copyright file="PublisherFixture.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Support;

using System.Security.Cryptography;
using System.Text.Json.Nodes;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Publisher.Commands;
using MuDynasty.Launcher.Publisher.Signing;
using MuDynasty.Launcher.TestKit;
using Org.BouncyCastle.Asn1.Nist;
using Org.BouncyCastle.Asn1.Pkcs;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Pkcs;
using Org.BouncyCastle.Security;
using ZstdSharp;

/// <summary>
/// A temporary folder with a small client version, the key files of the test keys, and the commands of the
/// publisher wired to fakes. Nothing outside the folder is written.
/// </summary>
internal sealed class PublisherFixture : IDisposable
{
    /// <summary>The password of every key file.</summary>
    public const string Password = "correct horse battery staple";

    private const int Iterations = 1000;

    /// <summary>Initializes a new instance of the <see cref="PublisherFixture"/> class.</summary>
    public PublisherFixture()
    {
        this.Root = Directory.CreateTempSubdirectory("mud-publisher-").FullName;
        this.Time = new FixedTimeProvider();
        this.Processes.Tags.Add("client-v1.0.0");
        foreach (var key in TestKeys.All)
        {
            this.WriteKeyFile(key);
        }

        this.AddFile("Main.exe", "MZ fake entry point");
        this.AddFile("MUnique.Client.Library.dll", "MZ fake library");
        this.AddFile("config.ini.template", "[Window]\r\nWidth=1024\r\n[Client]\r\nName=\r\n");
        this.AddFile("Data/Local/Item.bmd", new string('i', 5000));
        this.AddFile("Data/World1/terrain.ozj", new string('t', 9000));
        this.AddFile("Data/World1/empty.bin", string.Empty);
        this.AddFile("fonts/font.ttf", "font");
        this.AddFile("MuClient.lib", "a build artifact");
        this.AddFile("MuError.log", "local state");
        this.AddFile("config.ini", "local state");
        this.WriteBuildInfo();
        File.Copy(Path.Combine(RepositoryPaths.LauncherRoot, "publish", "publish-rules.json"), this.RulesPath);
    }

    /// <summary>Gets the temporary folder.</summary>
    public string Root { get; }

    /// <summary>Gets the version folder.</summary>
    public string Source => Path.Combine(this.Root, "version");

    /// <summary>Gets the site folder.</summary>
    public string Store => Path.Combine(this.Root, "dist");

    /// <summary>Gets the release register folder.</summary>
    public string Releases => Path.Combine(this.Root, "releases");

    /// <summary>Gets the rules file, a copy of the committed one.</summary>
    public string RulesPath => Path.Combine(this.Root, "publish-rules.json");

    /// <summary>Gets the keys input file.</summary>
    public string KeysInputPath => Path.Combine(this.Root, "keys-input.json");

    /// <summary>Gets the console.</summary>
    public FakeConsole Console { get; } = new();

    /// <summary>Gets the external programs.</summary>
    public FakeProcessRunner Processes { get; } = new();

    /// <summary>Gets the clock.</summary>
    public FixedTimeProvider Time { get; }

    /// <summary>Gets the writes to the site folder, in order.</summary>
    public IList<(string Key, string ContentType, string CacheControl)> Writes { get; } = [];

    /// <summary>Gets or sets the Authenticode verifier.</summary>
    public IAuthenticodeVerifier Authenticode { get; set; } = new AuthenticodeVerifier(checkRevocation: false);

    /// <summary>Gets or sets the reader of environment variables.</summary>
    public Func<string, string?> Variables { get; set; } = _ => null;

    /// <summary>Gets or sets the size limit of the manifest.</summary>
    public long MaxEnvelopeBytes { get; set; } = new LauncherLimits().MaxEnvelopeBytes;

    /// <summary>Gets the environment of the commands.</summary>
    public PublisherEnvironment Environment => new()
    {
        Console = this.Console,
        Time = this.Time,
        Processes = this.Processes,
        Authenticode = this.Authenticode,
        GetVariable = this.Variables,
        WorkingDirectory = this.Root,
        DefaultRoots = TestKeys.RootRing,
        KeyDerivationIterations = Iterations,
        MaxEnvelopeBytes = this.MaxEnvelopeBytes,
        OpenStore = folder => new SpyStore(folder, this.Writes),
    };

    /// <summary>The key file of a test key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The path.</returns>
    public string KeyPath(TestKey key) => Path.Combine(this.Root, key.KeyId + ".p8");

    /// <summary>Runs a command line.</summary>
    /// <param name="args">The command line.</param>
    /// <returns>The exit code.</returns>
    public int Run(params string[] args) => CommandLine.Run(this.Environment, args);

    /// <summary>Adds or replaces a file of the version.</summary>
    /// <param name="path">The relative path.</param>
    /// <param name="content">The content.</param>
    public void AddFile(string path, string content) => this.AddFile(path, Encoding.UTF8.GetBytes(content));

    /// <summary>Adds or replaces a file of the version.</summary>
    /// <param name="path">The relative path.</param>
    /// <param name="content">The content.</param>
    public void AddFile(string path, byte[] content)
    {
        var full = Path.Combine(this.Source, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, content);
    }

    /// <summary>Writes <c>build.json</c> with the byte order mark of Windows PowerShell.</summary>
    /// <param name="preset">The preset.</param>
    /// <param name="configuration">The configuration.</param>
    /// <param name="dirty">Whether the tree was dirty.</param>
    public void WriteBuildInfo(string preset = "windows-x64", string configuration = "Release", bool dirty = false)
    {
        var json = new JsonObject
        {
            ["preset"] = preset,
            ["configuration"] = configuration,
            ["sourceDirty"] = dirty,
            ["sourceCommit"] = "cb677fe510",
            ["sourcePath"] = "C:\\somewhere",
        };
        Directory.CreateDirectory(this.Source);
        File.WriteAllText(Path.Combine(this.Source, "build.json"), json.ToJsonString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    /// <summary>A keys input which matches the test keys.</summary>
    /// <param name="version">The version.</param>
    /// <param name="mutate">A change to the document, or null.</param>
    public void WriteKeysInput(long version = 1, Action<JsonObject>? mutate = null)
    {
        var builder = new KeysBuilder { Version = version };
        var document = builder.BuildDocument();
        var input = new JsonObject
        {
            ["version"] = version,
            ["expiresAt"] = TestClock.Format(TestClock.Now.AddDays(365)),
            ["keys"] = document["keys"]!.DeepClone(),
            ["revoked"] = document["revoked"]!.DeepClone(),
            ["minimumManifestSequence"] = new JsonObject { ["stable"] = 1, ["test"] = 1 },
        };
        mutate?.Invoke(input);
        File.WriteAllText(this.KeysInputPath, input.ToJsonString());
    }

    /// <summary>Runs <c>keys</c> with the first test root.</summary>
    /// <param name="version">The version.</param>
    /// <param name="mutate">A change to the document, or null.</param>
    /// <returns>The exit code.</returns>
    public int PublishKeys(long version = 1, Action<JsonObject>? mutate = null)
    {
        this.WriteKeysInput(version, mutate);
        return this.Run(
            "keys",
            "--input",
            this.KeysInputPath,
            "--root-key",
            this.KeyPath(TestKeys.Root1),
            "--root-key-id",
            TestKeys.Root1.KeyId,
            "--store",
            this.Store,
            "--releases",
            this.Releases);
    }

    /// <summary>The command line of a publication to the stable channel.</summary>
    /// <param name="version">The version, which also gets a tag and the confirmation.</param>
    /// <param name="channel">The channel.</param>
    /// <param name="key">The channel key.</param>
    /// <param name="exec">The executables key.</param>
    /// <returns>The arguments.</returns>
    public List<string> PublishArguments(string version = "1.0.0", string channel = "stable", TestKey? key = null, TestKey? exec = null)
    {
        key ??= channel == "test" ? TestKeys.PubTest : TestKeys.PubStable;
        exec ??= TestKeys.Exec;
        this.Console.Line = version;
        if (!this.Processes.Tags.Contains($"client-v{version}"))
        {
            this.Processes.Tags.Add($"client-v{version}");
        }

        return
        [
            "publish", "--source", this.Source, "--store", this.Store, "--channel", channel, "--version", version,
            "--key", this.KeyPath(key), "--key-id", key.KeyId, "--exec-key", this.KeyPath(exec), "--exec-key-id", exec.KeyId,
            "--server-host", "play.mu-dynasty.invalid", "--server-port", "44405",
            "--base-url", "https://mu-dynasty.invalid/packs/", "--rules", this.RulesPath, "--releases", this.Releases,
        ];
    }

    /// <summary>Publishes to a channel and expects success.</summary>
    /// <param name="version">The version.</param>
    /// <param name="channel">The channel.</param>
    /// <param name="extra">More arguments.</param>
    /// <returns>The published manifest, read as a launcher does.</returns>
    public ClientManifest Publish(string version = "1.0.0", string channel = "stable", params string[] extra)
    {
        var code = this.Run([.. this.PublishArguments(version, channel), .. extra]);
        Assert.That(code, Is.Zero, this.Console.Text);
        return this.ReadManifest(channel);
    }

    /// <summary>Reads the published manifest with the readers of the launcher.</summary>
    /// <param name="channel">The channel.</param>
    /// <returns>The manifest.</returns>
    public ClientManifest ReadManifest(string channel = "stable")
    {
        var limits = new LauncherLimits();
        var now = this.Time.GetUtcNow();
        var keys = KeysReaderFactory.Create(TestKeys.RootRing, limits)
            .Read(this.ReadStore("manifests/keys.json"), new KeysReadOptions(0, now, TestClock.Tolerance));
        var options = new ManifestReadOptions(
            channel == "test" ? ManifestChannel.Test : ManifestChannel.Stable,
            0,
            now,
            TestClock.Tolerance);
        return ManifestReaderFactory.Create(TestKeys.RootRing, limits)
            .Read(this.ReadStore($"manifests/{channel}.json"), options, keys)
            .Manifest;
    }

    /// <summary>Reads a file of the site.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The content.</returns>
    public byte[] ReadStore(string key) => File.ReadAllBytes(Path.Combine(this.Store, key));

    /// <summary>The names of the packs of the site.</summary>
    /// <returns>The names.</returns>
    public IReadOnlyList<string> Packs()
        => [.. Directory.GetFiles(Path.Combine(this.Store, "packs")).Select(path => Path.GetFileName(path)!).Order(StringComparer.Ordinal)];

    /// <summary>Downloads every file of a manifest from the site as a launcher does, and checks the hashes.</summary>
    /// <param name="manifest">The manifest.</param>
    /// <returns>The content of each file by its path.</returns>
    public IReadOnlyDictionary<string, byte[]> Download(ClientManifest manifest)
    {
        var result = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var file in manifest.Files)
        {
            var pack = this.ReadStore("packs/" + file.Object.Pack);
            var stored = pack.AsSpan((int)file.Object.Offset, (int)file.Object.PackedSize).ToArray();
            Assert.That(Hashes.Of(stored), Is.EqualTo(file.Object.PackedSha256), file.Path.Value);
            byte[] content;
            if (file.Object.Encoding == ObjectEncoding.Zstd)
            {
                using var decompressor = new Decompressor();
                content = decompressor.Unwrap(stored).ToArray();
            }
            else
            {
                content = stored;
            }

            Assert.That(Hashes.Of(content), Is.EqualTo(file.Sha256), file.Path.Value);
            Assert.That(content, Has.Length.EqualTo(file.Size), file.Path.Value);
            result.Add(file.Path.Value, content);
        }

        return result;
    }

    /// <inheritdoc />
    public void Dispose() => Directory.Delete(this.Root, recursive: true);

    private void WriteKeyFile(TestKey key)
    {
        // The same derivation as TestKey, so that the documents verify with TestKeys.RootRing.
        var seed = SHA256.HashData(Encoding.UTF8.GetBytes("mu-dynasty test key: " + key.KeyId));
        var encrypted = EncryptedPrivateKeyInfoFactory.CreateEncryptedPrivateKeyInfo(
            NistObjectIdentifiers.IdAes256Cbc,
            PkcsObjectIdentifiers.IdHmacWithSha256,
            Password.ToCharArray(),
            RandomNumberGenerator.GetBytes(16),
            Iterations,
            new SecureRandom(),
            new Ed25519PrivateKeyParameters(seed, 0));
        File.WriteAllText(this.KeyPath(key), PemEncoding.WriteString("ENCRYPTED PRIVATE KEY", encrypted.GetEncoded()));
    }
}
