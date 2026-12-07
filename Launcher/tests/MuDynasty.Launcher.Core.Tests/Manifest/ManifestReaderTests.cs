// <copyright file="ManifestReaderTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Manifest;

using System.Text.Json.Nodes;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks the model and the rules which the vectors do not cover.</summary>
[TestFixture]
public class ManifestReaderTests
{
    /// <summary>A valid manifest is turned into the model.</summary>
    [Test]
    public void ValidManifestIsRead()
    {
        var builder = new ManifestBuilder().WithLauncher();
        builder.AddFile("Data/World1/map.att", new byte[4096], encoding: ObjectEncoding.Zstd);

        var manifest = builder.BuildVerified().Manifest;

        Assert.Multiple(() =>
        {
            Assert.That(manifest.Files, Has.Count.EqualTo(4));
            Assert.That(manifest.Packs, Has.Count.EqualTo(1));
            Assert.That(manifest.FilesByPath[ManifestPath.Create("MAIN.EXE")].Kind, Is.EqualTo(FileKind.Executable));
            Assert.That(manifest.FilesByPath, Is.SameAs(manifest.FilesByPath));
            Assert.That(manifest.Files[3].Object.Encoding, Is.EqualTo(ObjectEncoding.Zstd));
            Assert.That(manifest.Files[3].Object.PackedSize, Is.LessThan(4096));
            Assert.That(manifest.Launcher!.Version, Is.EqualTo("0.2.0"));
            Assert.That(manifest.Integrity.ProcessBlocklist, Has.Count.EqualTo(2));
            Assert.That(manifest.Client.Entry.Value, Is.EqualTo("Main.exe"));
        });
    }

    /// <summary>The file index follows a changed file list.</summary>
    [Test]
    public void FileIndexIsNotStaleAfterWith()
    {
        var manifest = new ManifestBuilder().BuildVerified().Manifest;
        _ = manifest.FilesByPath;

        var changed = manifest with { Files = [manifest.Files[0]] };

        Assert.That(changed.FilesByPath, Has.Count.EqualTo(1));
    }

    /// <summary>Unknown properties are ignored, so optional fields can be added without a new schema.</summary>
    [Test]
    public void UnknownPropertiesAreIgnored()
    {
        var builder = new ManifestBuilder().Mutate(m =>
        {
            m["future"] = new JsonObject { ["x"] = 1 };
            m["files"]![0]!["object"]!["url"] = "objects/ignored";
        });

        Assert.That(() => builder.BuildVerified(), Throws.Nothing);
    }

    /// <summary>A file of zero bytes needs a pack but no space in it.</summary>
    [Test]
    public void EmptyFileIsAccepted()
    {
        var builder = new ManifestBuilder().AddFile("Data/empty.txt", []);

        Assert.That(() => builder.BuildVerified(), Throws.Nothing);
    }

    /// <summary>The test channel is read with the keys of the test channel.</summary>
    [Test]
    public void TestChannelIsRead()
    {
        var verified = new ManifestBuilder { Channel = "test" }.BuildVerified();

        Assert.That(verified.KeyId, Is.EqualTo(TestKeys.PubTest.KeyId));
    }

    /// <summary>An extra signature of a revoked key does not spoil a manifest which is signed well enough.</summary>
    [Test]
    public void ExtraRevokedSignatureIsIgnored()
    {
        var bytes = new ManifestBuilder().BuildEnvelope(TestKeys.PubRevoked, TestKeys.PubStable, TestKeys.Exec);

        Assert.That(Read(bytes).KeyId, Is.EqualTo(TestKeys.PubStable.KeyId));
    }

    /// <summary>A launcher block is accepted when the second signer holds the launcher role.</summary>
    [Test]
    public void LauncherBlockNeedsTheLauncherRole()
    {
        var bytes = new ManifestBuilder().WithLauncher().BuildEnvelope(TestKeys.PubStable, TestKeys.Exec);

        Assert.That(Read(bytes).Manifest.Launcher, Is.Not.Null);
    }

    /// <summary>A root key never signs manifests, even if a hand made keys document lists it.</summary>
    [Test]
    public void RootKeyNeverSignsAManifest()
    {
        var keys = new KeysBuilder().BuildVerified();
        var rootAsPublisher = new PublishingKey(
            TestKeys.Root1.KeyId,
            TestKeys.Root1.PublicKey,
            new HashSet<ManifestChannel> { ManifestChannel.Stable },
            KeyRoles.Client | KeyRoles.Integrity,
            TestClock.Now.AddDays(1));
        keys = keys with { Document = keys.Document with { Keys = [.. keys.Document.Keys, rootAsPublisher] } };
        var bytes = new ManifestBuilder().BuildEnvelope(TestKeys.Root1, TestKeys.Exec);

        var exception = Assert.Throws<ManifestRejectedException>(() => Read(bytes, keys));

        Assert.That(exception!.Reason, Is.EqualTo(ManifestRejectionReason.KeyMissingRole));
    }

    /// <summary>The payload limit is checked.</summary>
    [Test]
    public void OversizedPayloadIsRejected()
        => AssertRejected(new ManifestBuilder(), ManifestRejectionReason.PayloadTooLarge, new LauncherLimits(MaxPayloadBytes: 100));

    /// <summary>The file count limit is checked.</summary>
    [Test]
    public void TooManyFilesAreRejected()
        => AssertRejected(new ManifestBuilder(), ManifestRejectionReason.LimitsExceeded, new LauncherLimits(MaxFiles: 2));

    /// <summary>The file size limit is checked.</summary>
    [Test]
    public void TooLargeFileIsRejected()
        => AssertRejected(new ManifestBuilder(), ManifestRejectionReason.LimitsExceeded, new LauncherLimits(MaxFileBytes: 4));

    /// <summary>Each broken field gives its reason.</summary>
    /// <param name="path">The JSON pointer like path of the field.</param>
    /// <param name="json">The new JSON value; "-" removes the field.</param>
    /// <param name="reason">The expected reason.</param>
    [TestCase("version", "\"1.0\"", ManifestRejectionReason.MalformedPayload)]
    [TestCase("version", "\"1.0.0\\n\"", ManifestRejectionReason.MalformedPayload)]
    [TestCase("version", "null", ManifestRejectionReason.MalformedPayload)]
    [TestCase("minLauncherVersion", "-", ManifestRejectionReason.MalformedPayload)]
    [TestCase("sequence", "\"20\"", ManifestRejectionReason.MalformedPayload)]
    [TestCase("sequence", "20.5", ManifestRejectionReason.MalformedPayload)]
    [TestCase("sequence", "0", ManifestRejectionReason.MalformedPayload)]
    [TestCase("sequence", "9007199254740992", ManifestRejectionReason.MalformedPayload)]
    [TestCase("schema", "\"1\"", ManifestRejectionReason.MalformedPayload)]
    [TestCase("schema", "-", ManifestRejectionReason.MalformedPayload)]
    [TestCase("product", "-", ManifestRejectionReason.MalformedPayload)]
    [TestCase("channel", "\"Stable\"", ManifestRejectionReason.WrongChannel)]
    [TestCase("publishedAt", "\"2026-11-30T00:00:00+00:00\"", ManifestRejectionReason.MalformedPayload)]
    [TestCase("expiresAt", "\"2027-12-30T00:00:00Z\"", ManifestRejectionReason.MalformedPayload)]
    [TestCase("expiresAt", "\"2026-01-01T00:00:00Z\"", ManifestRejectionReason.MalformedPayload)]
    [TestCase("server/host", "\"bad host\"", ManifestRejectionReason.MalformedPayload)]
    [TestCase("server/port", "65536", ManifestRejectionReason.MalformedPayload)]
    [TestCase("client/entry", "\"../Main.exe\"", ManifestRejectionReason.InvalidPath)]
    [TestCase("client/entry", "\"Data/Local/Item.bmd\"", ManifestRejectionReason.InvalidEntry)]
    [TestCase("client/userFolderName", "\"..\"", ManifestRejectionReason.InvalidEntry)]
    [TestCase("client/userFolderName", "\"a/b\"", ManifestRejectionReason.InvalidEntry)]
    [TestCase("client/userFolderName", "\"CON\"", ManifestRejectionReason.InvalidEntry)]
    [TestCase("client/protocolVersion", "\"1\"", ManifestRejectionReason.MalformedPayload)]
    [TestCase("baseUrls", "[]", ManifestRejectionReason.MalformedPayload)]
    [TestCase("baseUrls", "[null]", ManifestRejectionReason.MalformedPayload)]
    [TestCase("baseUrls", "[\"ftp://host/\"]", ManifestRejectionReason.InvalidUrl)]
    [TestCase("baseUrls", "[\"packs/\"]", ManifestRejectionReason.InvalidUrl)]
    [TestCase("baseUrls", "[\"https://host/packs\"]", ManifestRejectionReason.InvalidUrl)]
    [TestCase("baseUrls", "[\"https://host/?x=/\"]", ManifestRejectionReason.InvalidUrl)]
    [TestCase("baseUrls", "[\"https://user@host/\"]", ManifestRejectionReason.InvalidUrl)]
    [TestCase("packs", "[]", ManifestRejectionReason.MalformedPayload)]
    [TestCase("packs", "[null]", ManifestRejectionReason.MalformedPayload)]
    [TestCase("packs/0/size", "0", ManifestRejectionReason.MalformedPayload)]
    [TestCase("packs/0/size", "25165825", ManifestRejectionReason.LimitsExceeded)]
    [TestCase("files", "[]", ManifestRejectionReason.MalformedPayload)]
    [TestCase("files", "[null]", ManifestRejectionReason.MalformedPayload)]
    [TestCase("files/0/object", "null", ManifestRejectionReason.MalformedPayload)]
    [TestCase("files/0/size", "-1", ManifestRejectionReason.MalformedPayload)]
    [TestCase("files/0/kind", "\"Executable\"", ManifestRejectionReason.MalformedPayload)]
    [TestCase("files/0/kind", "\"data\"", ManifestRejectionReason.InconsistentFile)]
    [TestCase("files/0/sha256", "\"ABC\"", ManifestRejectionReason.MalformedPayload)]
    [TestCase("files/0/object/encoding", "\"gzip\"", ManifestRejectionReason.MalformedPayload)]
    [TestCase("files/0/object/offset", "-1", ManifestRejectionReason.MalformedPayload)]
    [TestCase("files/0/object/offset", "9223372036854775807", ManifestRejectionReason.InconsistentFile)]
    [TestCase("files/0/size", "1", ManifestRejectionReason.InconsistentFile)]
    [TestCase("integrity", "null", ManifestRejectionReason.MalformedPayload)]
    [TestCase("integrity/allowedExtraFiles", "[\"/x\"]", ManifestRejectionReason.MalformedPayload)]
    [TestCase("integrity/allowedExtraFiles", "[\"***\"]", ManifestRejectionReason.MalformedPayload)]
    [TestCase("integrity/allowedExtraFiles", "[\"a\",\"a\"]", ManifestRejectionReason.MalformedPayload)]
    [TestCase("integrity/processBlocklist", "[{}]", ManifestRejectionReason.MalformedPayload)]
    [TestCase("integrity/processBlocklist", "[{\"image\":\"a.exe\",\"windowTitle\":\"abc\"}]", ManifestRejectionReason.MalformedPayload)]
    [TestCase("integrity/processBlocklist", "[{\"windowTitle\":\"ab\"}]", ManifestRejectionReason.MalformedPayload)]
    [TestCase("integrity/processBlocklist", "[{\"image\":\"c:\\\\a.exe\"}]", ManifestRejectionReason.MalformedPayload)]
    [TestCase("integrity/fullCheckIntervalDays", "91", ManifestRejectionReason.MalformedPayload)]
    [TestCase(
        "fullPackage",
        "{\"url\":\"http://host/a.zip\",\"size\":1,\"sha256\":\"0000000000000000000000000000000000000000000000000000000000000000\"}",
        ManifestRejectionReason.InvalidUrl)]
    public void BrokenFieldIsRejected(string path, string json, ManifestRejectionReason reason)
    {
        var builder = new ManifestBuilder().Mutate(document =>
        {
            var segments = path.Split('/');
            JsonNode parent = document;
            foreach (var segment in segments[..^1])
            {
                parent = int.TryParse(segment, CultureInfo.InvariantCulture, out var index) ? parent[index]! : parent[segment]!;
            }

            if (json == "-")
            {
                parent.AsObject().Remove(segments[^1]);
            }
            else
            {
                parent[segments[^1]] = JsonNode.Parse(json);
            }
        });

        AssertRejected(builder, reason);
    }

    /// <summary>A launcher feed must be a web URL.</summary>
    [Test]
    public void LauncherFeedMustBeAWebUrl()
        => AssertRejected(new ManifestBuilder().WithLauncher(feed: "file:///c:/feed/"), ManifestRejectionReason.InvalidUrl);

    /// <summary>A launcher feed ends with '/', as the schema requires.</summary>
    /// <param name="feed">The feed.</param>
    [TestCase("https://host/launcher")]
    [TestCase("https://host/launcher/?x=/")]
    [TestCase("https://host/launcher/#/")]
    public void LauncherFeedMustEndWithSlash(string feed)
        => AssertRejected(new ManifestBuilder().WithLauncher(feed: feed), ManifestRejectionReason.InvalidUrl);

    /// <summary>A file and a folder cannot share a name.</summary>
    [Test]
    public void FileUsedAsFolderIsRejected()
        => AssertRejected(
            new ManifestBuilder().AddFile("Data/local/item.bmd/extra", [1]),
            ManifestRejectionReason.DuplicatePath);

    /// <summary>The same pack cannot be listed twice.</summary>
    [Test]
    public void DuplicatePackIsRejected()
        => AssertRejected(
            new ManifestBuilder().Mutate(m => m["packs"]!.AsArray().Add(m["packs"]![0]!.DeepClone())),
            ManifestRejectionReason.InconsistentFile);

    /// <summary>A duplicate property is rejected at any depth, also among unknown ones.</summary>
    [Test]
    public void NestedDuplicatePropertyIsRejected()
    {
        var text = Encoding.UTF8.GetString(new ManifestBuilder().BuildPayload());
        var payload = Encoding.UTF8.GetBytes(text.Replace("\"schema\": 1,", "\"schema\": 1, \"x\": {\"a\": 1, \"a\": 2},", StringComparison.Ordinal));
        var bytes = TestSigner.CreateEnvelope(payload, TestSigningDomain.Manifest, TestKeys.PubStable, TestKeys.Exec);

        var exception = Assert.Throws<ManifestRejectedException>(() => Read(bytes));

        Assert.That(exception!.Reason, Is.EqualTo(ManifestRejectionReason.MalformedPayload));
    }

    /// <summary>A signed payload which is not JSON is malformed.</summary>
    /// <param name="payload">The payload.</param>
    [TestCase("not json")]
    [TestCase("[1]")]
    [TestCase("\uFEFF{}")]
    public void PayloadWhichIsNoDocumentIsRejected(string payload)
    {
        var bytes = TestSigner.CreateEnvelope(Encoding.UTF8.GetBytes(payload), TestSigningDomain.Manifest, TestKeys.PubStable, TestKeys.Exec);

        var exception = Assert.Throws<ManifestRejectedException>(() => Read(bytes));

        Assert.That(exception!.Reason, Is.EqualTo(ManifestRejectionReason.MalformedPayload));
    }

    /// <summary>Broken envelopes are rejected before any signature is looked at.</summary>
    /// <param name="property">The envelope property.</param>
    /// <param name="json">The new JSON value.</param>
    /// <param name="reason">The expected reason.</param>
    [TestCase("format", "\"mu-dynasty-envelope/2\"", ManifestRejectionReason.UnsupportedEnvelopeFormat)]
    [TestCase("format", "1", ManifestRejectionReason.MalformedEnvelope)]
    [TestCase("payload", "\"e30 =\"", ManifestRejectionReason.MalformedEnvelope)]
    [TestCase("payload", "\"\"", ManifestRejectionReason.MalformedEnvelope)]
    [TestCase("signatures", "[]", ManifestRejectionReason.MalformedEnvelope)]
    [TestCase("signatures", "[1]", ManifestRejectionReason.MalformedEnvelope)]
    [TestCase("signatures", "[{\"keyId\":\"test-pub-stable\",\"alg\":\"rsa\",\"sig\":\"AAAA\"}]", ManifestRejectionReason.MalformedEnvelope)]
    [TestCase("signatures", "[{\"keyId\":\"test-pub-stable\",\"alg\":\"ed25519\",\"sig\":\"AAAA\"}]", ManifestRejectionReason.MalformedEnvelope)]
    public void BrokenEnvelopeIsRejected(string property, string json, ManifestRejectionReason reason)
    {
        var envelope = JsonNode.Parse(new ManifestBuilder().BuildEnvelope())!.AsObject();
        envelope[property] = JsonNode.Parse(json);
        var bytes = TestJson.Serialize(envelope, "\n");

        var exception = Assert.Throws<ManifestRejectedException>(() => Read(bytes));

        Assert.That(exception!.Reason, Is.EqualTo(reason), exception.Detail);
    }

    /// <summary>An envelope has at most four signatures.</summary>
    [Test]
    public void FiveSignaturesAreRejected()
    {
        var bytes = new ManifestBuilder().BuildEnvelope(
            TestKeys.PubStable, TestKeys.Exec, TestKeys.PubStableNext, TestKeys.Unknown, TestKeys.PubTest);

        var exception = Assert.Throws<ManifestRejectedException>(() => Read(bytes));

        Assert.That(exception!.Reason, Is.EqualTo(ManifestRejectionReason.MalformedEnvelope));
    }

    private static VerifiedManifest Read(byte[] bytes, VerifiedKeys? keys = null, LauncherLimits? limits = null)
        => ManifestReaderFactory.Create(TestKeys.RootRing, limits ?? new LauncherLimits()).Read(
            bytes,
            new ManifestReadOptions(ManifestChannel.Stable, 0, TestClock.Now, TestClock.Tolerance),
            keys ?? new KeysBuilder().BuildVerified());

    private static void AssertRejected(ManifestBuilder builder, ManifestRejectionReason reason, LauncherLimits? limits = null)
    {
        var exception = Assert.Throws<ManifestRejectedException>(() => Read(builder.BuildEnvelope(), limits: limits));
        Assert.That(exception!.Reason, Is.EqualTo(reason), exception.Detail);
    }
}
