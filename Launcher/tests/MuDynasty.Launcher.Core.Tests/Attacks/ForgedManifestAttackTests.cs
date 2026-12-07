// <copyright file="ForgedManifestAttackTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Attacks;

using System.Text.Json.Nodes;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Tests.EndToEnd;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;

/// <summary>A1: somebody who controls what is served, but holds no publishing key.</summary>
[TestFixture]
[Category("Attack")]
public class ForgedManifestAttackTests
{
    private static ManifestBuilder Newer => new() { Sequence = AttackHarness.InstalledSequence + 1, Version = "6.6.6" };

    /// <summary>One changed byte of the signed payload breaks the signatures.</summary>
    [Test]
    public void A1OneChangedByteOfThePayloadIsRefused()
    {
        var envelope = JsonNode.Parse(Newer.BuildEnvelope())!.AsObject();
        var payload = Convert.FromBase64String(envelope["payload"]!.GetValue<string>());
        var host = Encoding.UTF8.GetString(payload).IndexOf("play.", StringComparison.Ordinal);
        payload[host] = (byte)'q';
        envelope["payload"] = Convert.ToBase64String(payload);

        var reason = AttackHarness.RejectionOf(() => AttackHarness.Read(Encoding.UTF8.GetBytes(envelope.ToJsonString())));

        Assert.That(reason, Is.EqualTo(ManifestRejectionReason.NoTrustedSignature));
    }

    /// <summary>A key which the keys document does not list signs nothing, even under the name of a listed key.</summary>
    /// <param name="stolenName">The id which the attacker writes next to the signature.</param>
    [TestCase("test-unknown")]
    [TestCase("test-pub-stable")]
    public void A1AnUnknownKeyIsRefused(string stolenName)
    {
        var envelope = JsonNode.Parse(Newer.BuildEnvelope(TestKeys.Unknown, TestKeys.Unknown))!.AsObject();
        foreach (var signature in envelope["signatures"]!.AsArray())
        {
            signature!["keyId"] = stolenName;
        }

        var reason = AttackHarness.RejectionOf(() => AttackHarness.Read(Encoding.UTF8.GetBytes(envelope.ToJsonString())));

        Assert.That(reason, Is.EqualTo(ManifestRejectionReason.NoTrustedSignature));
    }

    /// <summary>Signatures over the bare payload, or made for a keys document, are not signatures of a manifest.</summary>
    /// <param name="domain">The wrong domain.</param>
    [TestCase(TestSigningDomain.None)]
    [TestCase(TestSigningDomain.Keys)]
    public void A1ASignatureWithoutTheManifestDomainIsRefused(TestSigningDomain domain)
    {
        var envelope = TestSigner.CreateEnvelope(Newer.BuildPayload(), domain, TestKeys.PubStable, TestKeys.Exec);

        var reason = AttackHarness.RejectionOf(() => AttackHarness.Read(envelope));

        Assert.That(reason, Is.EqualTo(ManifestRejectionReason.NoTrustedSignature));
    }

    /// <summary>The root keys sign keys documents only; a stolen one does not sign a manifest directly.</summary>
    [Test]
    public void A1ARootKeyDoesNotSignAManifest()
    {
        var envelope = Newer.BuildEnvelope(TestKeys.Root1, TestKeys.Root2);

        Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(envelope)),
            Is.EqualTo(ManifestRejectionReason.NoTrustedSignature));
    }

    /// <summary>A signature which is repeated or accompanied by junk grants no role twice.</summary>
    [Test]
    public void A1RepeatingTheOneStolenKeyDoesNotGiveTheSecondRole()
    {
        var envelope = Newer.BuildEnvelope(TestKeys.PubStable, TestKeys.PubStable, TestKeys.PubStable, TestKeys.Unknown);

        Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(envelope)),
            Is.EqualTo(ManifestRejectionReason.KeyMissingRole));
    }

    /// <summary>A second "signatures" or "payload" property does not smuggle another document in.</summary>
    /// <param name="property">The repeated property.</param>
    [TestCase("payload")]
    [TestCase("signatures")]
    public void A1ARepeatedPropertyOfTheEnvelopeIsRefused(string property)
    {
        var text = Encoding.UTF8.GetString(Newer.BuildEnvelope());
        var extra = property == "payload" ? "\"payload\":\"AAAA\"," : "\"signatures\":[],";
        var doubled = text.Insert(text.IndexOf('{', StringComparison.Ordinal) + 1, extra);

        Assert.That(
            AttackHarness.RejectionOf(() => AttackHarness.Read(Encoding.UTF8.GetBytes(doubled))),
            Is.EqualTo(ManifestRejectionReason.MalformedEnvelope));
    }

    /// <summary>A forged update of an installed game shows an error: nothing changes and nothing starts.</summary>
    /// <param name="attack">Which forgery is served.</param>
    /// <returns>The task.</returns>
    [TestCase("changed byte")]
    [TestCase("unknown key")]
    [TestCase("no domain")]
    public async Task A1TheLauncherDoesNotPlayWithAForgedManifestAsync(string attack)
    {
        await using var harness = await AttackHarness.InstallAsync().ConfigureAwait(false);
        var before = harness.Install.SnapshotGame();
        var forged = harness.NewVersion("6.6.6", AttackHarness.InstalledSequence + 1)
            .AddFile(AttackHarness.Critical, "forged"u8.ToArray(), FileKind.Critical);
        var envelope = attack switch
        {
            "changed byte" => ChangeLastPayloadCharacter(forged.BuildEnvelope()),
            "unknown key" => forged.BuildEnvelope(TestKeys.Unknown, TestKeys.Unknown),
            _ => TestSigner.CreateEnvelope(forged.BuildPayload(), TestSigningDomain.None, TestKeys.PubStable, TestKeys.Exec),
        };
        harness.Cdn.AddPacks(forged.BuildPacks());
        harness.Cdn.Add("manifests/stable.json", envelope);

        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        AssertRefused(workflow, harness, before);

        // The only button is "retry", which asks again and is refused again.
        await workflow.PressAsync().ConfigureAwait(false);
        AssertRefused(workflow, harness, before);
    }

    private static void AssertRefused(
        ILauncherWorkflow workflow, LauncherHarness harness, IReadOnlyDictionary<string, byte[]> before)
    {
        Assert.Multiple(() =>
        {
            Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.Error));
            Assert.That(workflow.Current.Action, Is.EqualTo(PrimaryAction.Retry));
            Assert.That(workflow.Current.Message!.Code, Is.EqualTo(LauncherErrorCode.ManifestRejected));
            Assert.That(harness.Install.SnapshotGame(), Is.EquivalentTo(before));
        });
        AttackHarness.AssertTheGameNeverStarted(harness);
    }

    private static byte[] ChangeLastPayloadCharacter(byte[] envelope)
    {
        var document = JsonNode.Parse(envelope)!.AsObject();
        var payload = Convert.FromBase64String(document["payload"]!.GetValue<string>());
        payload[^3] ^= 0x01;
        document["payload"] = Convert.ToBase64String(payload);
        return Encoding.UTF8.GetBytes(document.ToJsonString());
    }
}
