// <copyright file="KeysReaderTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Security;

using System.Text.Json.Nodes;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks the keys rules which the vectors do not cover.</summary>
[TestFixture]
public class KeysReaderTests
{
    /// <summary>A valid document is turned into the model.</summary>
    [Test]
    public void ValidDocumentIsRead()
    {
        var verified = new KeysBuilder().BuildVerified();

        Assert.Multiple(() =>
        {
            Assert.That(verified.Document.Version, Is.EqualTo(KeysBuilder.DefaultVersion));
            Assert.That(verified.Document.Revoked, Does.Contain(TestKeys.PubRevoked.KeyId));
            Assert.That(verified.Document.MinimumManifestSequence[ManifestChannel.Stable], Is.EqualTo(5));
            var exec = verified.Document.Keys.Single(key => key.KeyId == TestKeys.Exec.KeyId);
            Assert.That(exec.Roles, Is.EqualTo(KeyRoles.Executables | KeyRoles.Launcher));
            Assert.That(exec.Channels, Is.EquivalentTo(new[] { ManifestChannel.Stable, ManifestChannel.Test }));
        });
    }

    /// <summary>An envelope over 64 KB is rejected.</summary>
    [Test]
    public void OversizedEnvelopeIsRejected()
        => AssertRejected(new byte[(64 * 1024) + 1], KeysRejectionReason.EnvelopeTooLarge);

    /// <summary>An unknown envelope format is malformed for keys.</summary>
    [Test]
    public void UnknownFormatIsMalformed()
        => AssertRejected("{\"format\":\"x\"}"u8.ToArray(), KeysRejectionReason.MalformedEnvelope);

    /// <summary>A key may not reuse the public key of another key, which would let one secret sign twice.</summary>
    [Test]
    public void RepeatedPublicKeyIsRejected()
    {
        var builder = new KeysBuilder().Mutate(document =>
        {
            var copy = document["keys"]![0]!.DeepClone();
            copy["keyId"] = "second-name";
            copy["roles"] = new JsonArray("executables");
            document["keys"]!.AsArray().Add(copy);
        });

        AssertRejected(builder.BuildEnvelope(), KeysRejectionReason.InvalidKey);
    }

    /// <summary>A publishing key may not carry the public key of a root.</summary>
    [Test]
    public void RootPublicKeyUnderAnotherNameIsRejected()
    {
        var builder = new KeysBuilder().Mutate(
            document => document["keys"]![0]!["publicKey"] = Convert.ToBase64String(TestKeys.Root2.PublicKey.Span));

        AssertRejected(builder.BuildEnvelope(), KeysRejectionReason.InvalidKey);
    }

    /// <summary>A revoked key may not be listed as active.</summary>
    [Test]
    public void RevokedActiveKeyIsRejected()
    {
        var builder = new KeysBuilder();
        builder.Revoked.Add(TestKeys.PubStable.KeyId);

        AssertRejected(builder.BuildEnvelope(), KeysRejectionReason.InvalidKey);
    }

    /// <summary>A repeated key id is rejected.</summary>
    [Test]
    public void RepeatedKeyIdIsRejected()
    {
        var builder = new KeysBuilder().AddKey(TestKeys.PubStable, ["stable"], ["client"], TestClock.Now.AddDays(1));

        AssertRejected(builder.BuildEnvelope(), KeysRejectionReason.InvalidKey);
    }

    /// <summary>Each broken field gives its reason.</summary>
    /// <param name="property">The property of the document, or of its first key after "key/".</param>
    /// <param name="json">The new JSON value.</param>
    /// <param name="reason">The expected reason.</param>
    [TestCase("schema", "2", KeysRejectionReason.UnsupportedSchema)]
    [TestCase("schema", "\"1\"", KeysRejectionReason.MalformedPayload)]
    [TestCase("product", "\"x\"", KeysRejectionReason.WrongProduct)]
    [TestCase("product", "1", KeysRejectionReason.MalformedPayload)]
    [TestCase("version", "0", KeysRejectionReason.MalformedPayload)]
    [TestCase("publishedAt", "\"2026-12-03T00:00:00Z\"", KeysRejectionReason.NotYetValid)]
    [TestCase("publishedAt", "\"yesterday\"", KeysRejectionReason.MalformedPayload)]
    [TestCase("keys", "[]", KeysRejectionReason.MalformedPayload)]
    [TestCase("keys", "[null]", KeysRejectionReason.MalformedPayload)]
    [TestCase("revoked", "[null]", KeysRejectionReason.MalformedPayload)]
    [TestCase("revoked", "null", KeysRejectionReason.MalformedPayload)]
    [TestCase("minimumManifestSequence", "{\"beta\":1}", KeysRejectionReason.MalformedPayload)]
    [TestCase("minimumManifestSequence", "{\"stable\":-1}", KeysRejectionReason.MalformedPayload)]
    [TestCase("key/keyId", "\"A\"", KeysRejectionReason.MalformedPayload)]
    [TestCase("key/publicKey", "\"AAAA\"", KeysRejectionReason.InvalidKey)]
    [TestCase("key/publicKey", "\"%\"", KeysRejectionReason.InvalidKey)]
    [TestCase("key/channels", "[]", KeysRejectionReason.InvalidKey)]
    [TestCase("key/channels", "[\"beta\"]", KeysRejectionReason.MalformedPayload)]
    [TestCase("key/roles", "[]", KeysRejectionReason.InvalidKey)]
    [TestCase("key/roles", "[\"admin\"]", KeysRejectionReason.MalformedPayload)]
    [TestCase("key/notAfter", "\"never\"", KeysRejectionReason.MalformedPayload)]
    public void BrokenFieldIsRejected(string property, string json, KeysRejectionReason reason)
    {
        var builder = new KeysBuilder().Mutate(document =>
        {
            var target = property.StartsWith("key/", StringComparison.Ordinal) ? document["keys"]![0]! : document;
            target[property.Split('/')[^1]] = JsonNode.Parse(json);
        });

        AssertRejected(builder.BuildEnvelope(), reason);
    }

    private static void AssertRejected(byte[] bytes, KeysRejectionReason reason)
    {
        var reader = KeysReaderFactory.Create(TestKeys.RootRing, new LauncherLimits());

        var exception = Assert.Throws<KeysRejectedException>(
            () => reader.Read(bytes, new KeysReadOptions(0, TestClock.Now, TestClock.Tolerance)));

        Assert.That(exception!.Reason, Is.EqualTo(reason), exception.Detail);
    }
}
