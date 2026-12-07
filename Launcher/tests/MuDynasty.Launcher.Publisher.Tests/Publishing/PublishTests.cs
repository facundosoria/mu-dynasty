// <copyright file="PublishTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Publishing;

using System.Security.Cryptography;
using System.Text.Json.Nodes;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Publisher.Building;
using MuDynasty.Launcher.Publisher.Storage;
using MuDynasty.Launcher.Publisher.Tests.Support;
using MuDynasty.Launcher.TestKit;

/// <summary>Whole publications to a folder store.</summary>
[TestFixture]
public class PublishTests : PublisherTestBase
{
    /// <summary>Publishes the keys of every test.</summary>
    [SetUp]
    public void PublishKeys() => Assert.That(this.Fixture.PublishKeys(), Is.Zero);

    /// <summary>The published site reads back as a launcher reads it, and every file can be downloaded.</summary>
    [Test]
    public void RoundTripWithTheLauncherReader()
    {
        var manifest = this.Fixture.Publish();
        var files = this.Fixture.Download(manifest);

        Assert.That(manifest.Sequence, Is.EqualTo(1));
        Assert.That(manifest.Version, Is.EqualTo("1.0.0"));
        Assert.That(manifest.Server, Is.EqualTo(new ServerEndpoint("play.mu-dynasty.invalid", 44405)));
        Assert.That(manifest.Client.Entry.Value, Is.EqualTo("Main.exe"));
        Assert.That(manifest.Client.UserFolderName, Is.EqualTo("MU Dynasty"));
        Assert.That(manifest.ExpiresAt, Is.EqualTo(TestClock.Now.AddDays(90)));
        Assert.That(manifest.Files.Select(file => file.Path.Value), Is.Ordered.Using((IComparer<string>)StringComparer.Ordinal));
        Assert.That(files.Keys, Has.None.EqualTo("MuClient.lib").And.None.EqualTo("config.ini"));
        Assert.That(Encoding.UTF8.GetString(files["config.ini.template"]), Does.Contain("Name=MU Dynasty"));
        Assert.That(files["Data/World1/empty.bin"], Is.Empty);
        Assert.That(this.Fixture.ReadStore("manifests/stable/1.json"), Is.EqualTo(this.Fixture.ReadStore("manifests/stable.json")));
    }

    /// <summary>Programs and scripts outside the usual folders get kinds which the launcher accepts.</summary>
    [Test]
    public void CodeInTheDataFolderReadsBack()
    {
        this.Fixture.AddFile("Data/World1/settings.reg", "a registry file");
        this.Fixture.AddFile("Data/World1/helper.wsh", "a script setting");

        var manifest = this.Fixture.Publish();

        var kinds = manifest.Files.ToDictionary(file => file.Path.Value, file => file.Kind);
        Assert.That(kinds["Data/World1/settings.reg"], Is.EqualTo(FileKind.Executable));
        Assert.That(kinds["Data/World1/helper.wsh"], Is.EqualTo(FileKind.Critical));
    }

    /// <summary>The payload passes the committed schema.</summary>
    [Test]
    public void PayloadPassesTheSchema()
    {
        this.Fixture.Publish();
        var envelope = JsonNode.Parse(this.Fixture.ReadStore("manifests/stable.json"))!;
        var payload = Convert.FromBase64String(envelope["payload"]!.GetValue<string>());

        Assert.That(SchemaValidator.Validate(SchemaValidator.Manifest, payload), Is.Empty);
        Assert.That(envelope["signatures"]!.AsArray(), Has.Count.EqualTo(2));
    }

    /// <summary>Compressible files are stored as zstd; files which would not shrink stay as they are.</summary>
    [Test]
    public void CompressionIsOnlyKeptWhenItSaves()
    {
        this.Fixture.AddFile("Data/World1/random.ozj", RandomNumberGenerator.GetBytes(20_000));

        var manifest = this.Fixture.Publish();

        var byPath = manifest.Files.ToDictionary(file => file.Path.Value, file => file.Object.Encoding);
        Assert.That(byPath["Data/World1/terrain.ozj"], Is.EqualTo(ObjectEncoding.Zstd));
        Assert.That(byPath["Data/World1/random.ozj"], Is.EqualTo(ObjectEncoding.Identity));
    }

    /// <summary>The packs and the history are written before the current manifest.</summary>
    [Test]
    public void CurrentManifestIsWrittenLast()
    {
        this.Fixture.Writes.Clear();

        this.Fixture.Publish();

        var keys = this.Fixture.Writes.Select(write => write.Key).ToList();
        Assert.That(keys[^1], Is.EqualTo("manifests/stable.json"));
        Assert.That(keys.FindLastIndex(key => key.StartsWith("packs/", StringComparison.Ordinal)), Is.LessThan(keys.IndexOf("manifests/stable/1.json")));
        Assert.That(
            this.Fixture.Writes.Single(write => write.Key == "manifests/stable.json").CacheControl,
            Is.EqualTo("public, max-age=60"));
        Assert.That(
            this.Fixture.Writes.First(write => write.Key.StartsWith("packs/", StringComparison.Ordinal)).CacheControl,
            Is.EqualTo("public, max-age=31536000, immutable"));
        Assert.That(Encoding.ASCII.GetString(this.Fixture.ReadStore("_headers")), Does.Contain("/packs/*").And.Contain("immutable"));
        Assert.That(File.Exists(Path.Combine(this.Fixture.Store, "404.html")), Is.True);
    }

    /// <summary>A second version only writes what changed and keeps pointing to the older pack.</summary>
    [Test]
    public void SecondPublicationOnlyWritesTheChange()
    {
        var first = this.Fixture.Publish();
        var firstPacks = this.Fixture.Packs();
        this.Fixture.AddFile("Data/Local/Item.bmd", new string('j', 5000));
        this.Fixture.Writes.Clear();

        var second = this.Fixture.Publish("1.0.1");

        Assert.That(second.Sequence, Is.EqualTo(2));
        var written = this.Fixture.Writes.Where(write => write.Key.StartsWith("packs/", StringComparison.Ordinal)).ToList();
        Assert.That(written, Has.Count.EqualTo(1));
        var newPack = written[0].Key["packs/".Length..];
        Assert.That(
            second.Files.Where(file => file.Object.Pack.ToString() == newPack).Select(file => file.Path.Value),
            Is.EqualTo(new[] { "Data/Local/Item.bmd" }));
        foreach (var file in second.Files.Where(file => file.Path.Value != "Data/Local/Item.bmd" && file.Size > 0))
        {
            Assert.That(file.Object, Is.EqualTo(first.FilesByPath[file.Path].Object), file.Path.Value);
        }

        Assert.That(this.Fixture.Packs(), Is.SupersetOf(firstPacks));
        Assert.That(this.Fixture.Console.Text, Does.Contain($"Reused files: {second.Files.Count - 1}."));
        this.Fixture.Download(second);
    }

    /// <summary>Unchanged files are published again without writing any pack, renewing the expiration.</summary>
    [Test]
    public void RepublishingRenewsWithoutNewPacks()
    {
        var first = this.Fixture.Publish();
        this.Fixture.Time.Advance(TimeSpan.FromDays(60));
        this.Fixture.Writes.Clear();

        var second = this.Fixture.Publish();

        Assert.That(second.Sequence, Is.EqualTo(2));
        Assert.That(second.ExpiresAt, Is.GreaterThan(first.ExpiresAt));
        Assert.That(this.Fixture.Writes.Select(write => write.Key), Has.None.StartsWith("packs/"));
    }

    /// <summary>An expired channel can go on: its manifest is read as of its publication.</summary>
    [Test]
    public void ExpiredChannelContinues()
    {
        this.Fixture.Publish();
        this.Fixture.Time.Advance(TimeSpan.FromDays(150));

        Assert.That(this.Fixture.Publish("1.0.1").Sequence, Is.EqualTo(2));
    }

    /// <summary>When most of the old packs is unused, everything is packed again and no file changes.</summary>
    [Test]
    public void MostlyUnusedPacksAreCompacted()
    {
        this.Fixture.AddFile("Data/World1/big.ozj", RandomNumberGenerator.GetBytes(200_000));
        this.Fixture.Publish();
        File.Delete(Path.Combine(this.Fixture.Source, "Data", "World1", "big.ozj"));

        var second = this.Fixture.Publish("1.0.1");

        Assert.That(this.Fixture.Console.Text, Does.Contain("compacted"));
        Assert.That(second.Packs, Has.Count.EqualTo(1));
        Assert.That(second.Packs[0].Size, Is.LessThan(10_000));
        this.Fixture.Download(second);
    }

    /// <summary>The packs of the previous manifest stay one more version, older ones are removed.</summary>
    [Test]
    public void OldPacksArePrunedAfterOneMoreVersion()
    {
        this.Fixture.Publish();
        var original = this.Fixture.Packs().Single();
        this.Fixture.AddFile("Data/World1/big.ozj", RandomNumberGenerator.GetBytes(200_000));
        this.Fixture.AddFile("Data/Local/Item.bmd", new string('j', 5000));
        this.Fixture.AddFile("Data/World1/terrain.ozj", new string('u', 9000));
        this.Fixture.AddFile("Main.exe", "MZ second");
        this.Fixture.AddFile("MUnique.Client.Library.dll", "MZ second library");
        this.Fixture.AddFile("fonts/font.ttf", "font 2");
        this.Fixture.AddFile("config.ini.template", "[Client]\r\nName=\r\n");

        var second = this.Fixture.Publish("1.0.1");
        Assert.That(this.Fixture.Packs(), Does.Contain(original));
        var third = this.Fixture.Publish("1.0.2");

        Assert.That(this.Fixture.Packs(), Does.Not.Contain(original));
        Assert.That(this.Fixture.Packs(), Is.EquivalentTo(second.Packs.Union(third.Packs).Select(pack => pack.Sha256.ToString())));
    }

    /// <summary>The history keeps the last twenty manifests.</summary>
    [Test]
    public void HistoryKeepsTwentyManifests()
    {
        for (var i = 0; i < SiteLayout.HistoryLength + 2; i++)
        {
            this.Fixture.Publish();
        }

        var history = Directory.GetFiles(Path.Combine(this.Fixture.Store, "manifests", "stable"));
        Assert.That(history, Has.Length.EqualTo(SiteLayout.HistoryLength));
        Assert.That(history.Select(Path.GetFileName), Has.None.EqualTo("2.json").And.Some.EqualTo("22.json"));
    }

    /// <summary>Large files go to several packs of at most 24 MiB.</summary>
    [Test]
    [Category("Slow")]
    public void PacksStayBelowTheirLimit()
    {
        for (var i = 0; i < 3; i++)
        {
            this.Fixture.AddFile($"Data/World1/large{i}.ozj", RandomNumberGenerator.GetBytes(10 * 1024 * 1024));
        }

        var manifest = this.Fixture.Publish();

        Assert.That(manifest.Packs, Has.Count.GreaterThan(1));
        Assert.That(manifest.Packs.Select(pack => pack.Size), Is.All.LessThanOrEqualTo(24 * 1024 * 1024));
        this.Fixture.Download(manifest);
    }

    /// <summary>A file which does not fit in a pack even compressed stops the publication.</summary>
    [Test]
    [Category("Slow")]
    public void FileLargerThanAPackIsRefused()
    {
        this.Fixture.AddFile("Data/World1/huge.ozj", RandomNumberGenerator.GetBytes((24 * 1024 * 1024) + 1));

        Assert.That(this.Fixture.Run([.. this.Fixture.PublishArguments()]), Is.EqualTo(2));
        Assert.That(File.Exists(Path.Combine(this.Fixture.Store, "manifests", "stable.json")), Is.False);
    }

    /// <summary>A damaged pack of the folder is not reused.</summary>
    [Test]
    public void DamagedPackIsWrittenAgain()
    {
        this.Fixture.Publish();
        var path = Path.Combine(this.Fixture.Store, "packs", this.Fixture.Packs().Single());
        var bytes = File.ReadAllBytes(path);
        bytes[0] ^= 0xFF;
        File.WriteAllBytes(path, bytes);

        var second = this.Fixture.Publish("1.0.1");

        this.Fixture.Download(second);
    }

    /// <summary>A dry run does everything but write.</summary>
    [Test]
    public void DryRunWritesNothing()
    {
        var before = Snapshot(this.Fixture.Root);
        this.Fixture.Writes.Clear();
        var arguments = this.Fixture.PublishArguments();
        this.Fixture.Console.Line = null;

        var code = this.Fixture.Run([.. arguments, "--dry-run", "--full-package", Path.Combine(this.Fixture.Root, "full.zip")]);

        Assert.That(code, Is.Zero, this.Fixture.Console.Text);
        Assert.That(this.Fixture.Console.Text, Does.Contain("distinct objects").And.Contain("critical:"));
        Assert.That(this.Fixture.Writes, Is.Empty);
        Assert.That(Snapshot(this.Fixture.Root), Is.EqualTo(before));
    }

    /// <summary>The version folder is never changed.</summary>
    [Test]
    public void SourceIsNotModified()
    {
        var before = Snapshot(this.Fixture.Source);

        this.Fixture.Publish();

        Assert.That(Snapshot(this.Fixture.Source), Is.EqualTo(before));
    }

    /// <summary>Publishing needs the version typed again.</summary>
    [Test]
    public void UnconfirmedPublicationWritesNothing()
    {
        var arguments = this.Fixture.PublishArguments();
        this.Fixture.Console.Line = "1.0.1";

        Assert.That(this.Fixture.Run([.. arguments]), Is.EqualTo(2));
        Assert.That(Directory.Exists(Path.Combine(this.Fixture.Store, "packs")), Is.False);
        Assert.That(File.Exists(Path.Combine(this.Fixture.Releases, "stable.log")), Is.False);
    }

    /// <summary>The changed executables are shown with their old and new hashes, by publish and by plan.</summary>
    [Test]
    public void ChangedExecutablesAreShown()
    {
        var first = this.Fixture.Publish();
        this.Fixture.AddFile("Main.exe", "MZ patched");

        var code = this.Fixture.Run(
        [
            "plan", "--source", this.Fixture.Source, "--store", this.Fixture.Store, "--channel", "stable",
            "--rules", this.Fixture.RulesPath, "--releases", this.Fixture.Releases,
        ]);

        Assert.That(code, Is.Zero, this.Fixture.Console.Text);
        var old = first.FilesByPath[ManifestPath.Create("Main.exe")].Sha256.ToString();
        Assert.That(this.Fixture.Console.Text, Does.Contain("Executables which change: 1").And.Contain("old " + old));
    }

    /// <summary>A lost site folder does not restart the sequence: the register remembers it.</summary>
    [Test]
    public void LostFolderKeepsTheSequence()
    {
        this.Fixture.Publish();
        this.Fixture.Publish("1.0.1");
        Directory.Delete(this.Fixture.Store, recursive: true);
        Assert.That(this.Fixture.PublishKeys(2), Is.Zero);

        Assert.That(this.Fixture.Publish("1.0.2").Sequence, Is.EqualTo(3));
    }

    /// <summary>A folder which lacks the packs of the other channel would break it when deployed.</summary>
    [Test]
    public void MissingPacksOfTheOtherChannelStop()
    {
        this.Fixture.Publish("1.0.0", "test");
        File.Delete(Path.Combine(this.Fixture.Store, "packs", this.Fixture.Packs().Single()));

        Assert.That(this.Fixture.Run([.. this.Fixture.PublishArguments()]), Is.EqualTo(3));
    }

    /// <summary>The launcher block is carried over to the next publication.</summary>
    [Test]
    public void LauncherReleaseIsKept()
    {
        var hash = new string('a', 64);
        this.Fixture.Publish(
            "1.0.0",
            "stable",
            [
                "--launcher-version", "0.2.0",
                "--launcher-feed", "https://github.invalid/mu-dynasty/launcher/",
                "--launcher-package-sha256", hash,
            ]);

        var second = this.Fixture.Publish("1.0.1");

        Assert.That(second.Launcher!.Version, Is.EqualTo("0.2.0"));
        Assert.That(second.Launcher.PackageSha256.ToString(), Is.EqualTo(hash));
    }

    /// <summary>Wrong settings are refused before anything happens.</summary>
    /// <param name="option">The option.</param>
    /// <param name="value">Its value.</param>
    /// <param name="code">The exit code.</param>
    [TestCase("--base-url", "http://example.com/packs/", 1)]
    [TestCase("--base-url", "https://example.com/packs", 1)]
    [TestCase("--expires-in-days", "181", 1)]
    [TestCase("--launcher-version", "0.2.0", 1)]
    [TestCase("--full-package-url", "https://mega.invalid/file", 1)]
    [TestCase("--server-port", "0", 1)]
    [TestCase("--server-port", "65536", 1)]
    [TestCase("--server-port", "port", 1)]
    [TestCase("--server-host", "bad host", 1)]
    [TestCase("--server-host", "-play.example.com", 1)]
    [TestCase("--server-host", "play.example.com:44405", 1)]
    [TestCase("--base-url", "https://example.com/packs/?a=/", 1)]
    [TestCase("--base-url", "https://example.com/packs/#/", 1)]
    [TestCase("--base-url", "https://user:secret@example.com/packs/", 1)]
    [TestCase("--base-url", "HTTPS://example.com/packs/", 1)]
    [TestCase("--base-url", "https://mu-dynasty.invalid/packs/", 1)]
    [TestCase("--min-launcher-version", "1.0", 1)]
    [TestCase("--protocol-version", "1234", 1)]
    public void WrongSettingsAreRefused(string option, string value, int code)
    {
        var arguments = this.Fixture.PublishArguments();

        // An option which takes one value replaces the default; --base-url adds another address.
        var index = arguments.IndexOf(option);
        if (index >= 0 && option != "--base-url")
        {
            arguments[index + 1] = value;
        }
        else
        {
            arguments.AddRange([option, value]);
        }

        this.AssertRefusedAtOnce(arguments, code);
    }

    /// <summary>A launcher release with a wrong version or feed is refused at once.</summary>
    /// <param name="version">The launcher version.</param>
    /// <param name="feed">The feed.</param>
    [TestCase("two", "https://github.invalid/launcher/")]
    [TestCase("0.2.0", "https://github.invalid/launcher")]
    [TestCase("0.2.0", "https://github.invalid/launcher/?a=/")]
    [TestCase("0.2.0", "http://github.invalid/launcher/")]
    public void WrongLauncherReleaseIsRefused(string version, string feed)
        => this.AssertRefusedAtOnce(
        [
            .. this.Fixture.PublishArguments(), "--launcher-version", version, "--launcher-feed", feed,
            "--launcher-package-sha256", new string('a', 64),
        ],
        1);

    /// <summary>A signing failure removes the packs added by that run and leaves the folder as it was.</summary>
    [Test]
    public void FailedSigningLeavesThePacksAsTheyWere()
    {
        this.Fixture.Publish();
        var packs = this.Fixture.Packs();
        var current = this.Fixture.ReadStore("manifests/stable.json");
        this.Fixture.AddFile("Data/Local/Item.bmd", new string('j', 5000));
        this.Fixture.MaxEnvelopeBytes = 100;
        this.Fixture.Writes.Clear();

        var code = this.Fixture.Run([.. this.Fixture.PublishArguments("1.0.1")]);

        Assert.That(code, Is.EqualTo(2), this.Fixture.Console.Text);
        Assert.That(this.Fixture.Writes.Select(write => write.Key), Has.Some.StartsWith("packs/"));
        Assert.That(this.Fixture.Packs(), Is.EqualTo(packs));
        Assert.That(this.Fixture.ReadStore("manifests/stable.json"), Is.EqualTo(current));
        Assert.That(File.ReadAllLines(Path.Combine(this.Fixture.Releases, "stable.log")), Has.Length.EqualTo(1));
    }

    /// <summary>A failure after the packs, here of the full package, removes them too.</summary>
    [Test]
    public void FailedFullPackageLeavesNoPacks()
    {
        var folder = Directory.CreateDirectory(Path.Combine(this.Fixture.Root, "taken.zip")).FullName;

        var code = this.Fixture.Run([.. this.Fixture.PublishArguments(), "--full-package", folder]);

        Assert.That(code, Is.EqualTo(3), this.Fixture.Console.Text);
        Assert.That(this.Fixture.Writes.Select(write => write.Key), Has.Some.StartsWith("packs/"));
        Assert.That(this.Fixture.Packs(), Is.Empty);
    }

    /// <summary>A pack which was already there stays, even when the failed run had to write it again.</summary>
    [Test]
    public void FailedRunKeepsThePacksWhichWereThere()
    {
        this.Fixture.Publish();
        var packs = this.Fixture.Packs();
        File.WriteAllText(Path.Combine(this.Fixture.Store, "packs", packs.Single()), "damaged");
        this.Fixture.MaxEnvelopeBytes = 100;

        Assert.That(this.Fixture.Run([.. this.Fixture.PublishArguments("1.0.1")]), Is.EqualTo(2));
        Assert.That(this.Fixture.Packs(), Is.EqualTo(packs));
    }

    /// <summary>An envelope close to the limit of the launchers is announced.</summary>
    [Test]
    public void LargeEnvelopeIsAnnounced()
    {
        this.Fixture.Publish();
        Assert.That(this.Fixture.Console.Text, Does.Not.Contain("% of the"));
        this.Fixture.MaxEnvelopeBytes = this.Fixture.ReadStore("manifests/stable.json").Length * 5 / 4;

        this.Fixture.Publish("1.0.1");

        Assert.That(this.Fixture.Console.Text, Does.Contain("% of the " + this.Fixture.MaxEnvelopeBytes));
    }

    /// <summary>A missing option is a usage error.</summary>
    [Test]
    public void MissingOptionIsAUsageError()
        => Assert.That(this.Fixture.Run("publish", "--channel", "stable"), Is.EqualTo(1));

    private static List<string> Snapshot(string folder)
        => Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(path => $"{path} {Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))}")
            .ToList();

    // Refused before any password is asked, and with nothing written.
    private void AssertRefusedAtOnce(List<string> arguments, int code)
    {
        var prompts = this.Fixture.Console.Prompts.Count;
        this.Fixture.Writes.Clear();

        Assert.That(this.Fixture.Run([.. arguments]), Is.EqualTo(code), this.Fixture.Console.Text);
        Assert.That(this.Fixture.Console.Prompts, Has.Count.EqualTo(prompts));
        Assert.That(this.Fixture.Writes, Is.Empty);
    }
}
