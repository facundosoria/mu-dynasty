// <copyright file="AuditTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Releases;

using System.Security.Cryptography;
using System.Text.Json.Nodes;
using MuDynasty.Launcher.Publisher.Releases;
using MuDynasty.Launcher.Publisher.Tests.Support;
using MuDynasty.Launcher.TestKit;

/// <summary>The release register and <c>audit</c>.</summary>
[TestFixture]
public class AuditTests : PublisherTestBase
{
    private string Log => Path.Combine(this.Fixture.Releases, "stable.log");

    /// <summary>Publishes two versions.</summary>
    [SetUp]
    public void PublishVersions()
    {
        Assert.That(this.Fixture.PublishKeys(), Is.Zero);
        this.Fixture.Publish();
        this.Fixture.Publish("1.0.1");
    }

    /// <summary>Each line names the hash of the line before and of what was published.</summary>
    [Test]
    public void RegisterIsChained()
    {
        var lines = File.ReadAllLines(this.Log);
        var first = JsonNode.Parse(lines[0])!;
        var second = JsonNode.Parse(lines[1])!;

        Assert.That(first["previous"]!.GetValue<string>(), Is.EqualTo(new string('0', 64)));
        Assert.That(second["previous"]!.GetValue<string>(), Is.EqualTo(Hash(Encoding.UTF8.GetBytes(lines[0]))));
        Assert.That(second["envelopeSha256"]!.GetValue<string>(), Is.EqualTo(Hash(this.Fixture.ReadStore("manifests/stable.json"))));
        Assert.That(second["version"]!.GetValue<string>(), Is.EqualTo("1.0.1"));
        Assert.That(second["sequence"]!.GetValue<long>(), Is.EqualTo(2));
        Assert.That(second["keyIds"]!.AsArray(), Has.Count.EqualTo(2));
        Assert.That(second["date"]!.GetValue<string>(), Is.EqualTo(TestClock.Format(TestClock.Now)));
        Assert.That(second["payloadSha256"]!.GetValue<string>(), Has.Length.EqualTo(64));
    }

    /// <summary>A changed or removed line breaks the chain, and nothing more is published.</summary>
    /// <param name="removed">Whether the first line is removed instead of changed.</param>
    [TestCase(true)]
    [TestCase(false)]
    public void TamperedRegisterIsDetected(bool removed)
    {
        var lines = File.ReadAllLines(this.Log);
        File.WriteAllLines(
            this.Log,
            removed ? lines[1..] : [lines[0].Replace("\"1.0.0\"", "\"9.9.9\"", StringComparison.Ordinal), lines[1]]);

        var exception = Assert.Throws<PublisherException>(
            () => ReleaseLog.ForChannel(this.Fixture.Releases, Core.Manifest.ManifestChannel.Stable).Read())!;

        Assert.That(exception.Code, Is.EqualTo(ExitCode.Signature));
        Assert.That(this.Fixture.Run([.. this.Fixture.PublishArguments("1.0.2")]), Is.EqualTo(4));
    }

    /// <summary>What the publisher wrote passes the audit.</summary>
    [Test]
    public void PublishedSitePasses()
        => Assert.That(this.Audit(this.Fixture.Store), Is.Zero, this.Fixture.Console.Text);

    /// <summary>A manifest or keys document which was not registered fails the audit.</summary>
    /// <param name="key">Where the unknown document appears.</param>
    [TestCase("manifests/stable.json")]
    [TestCase("manifests/stable/3.json")]
    [TestCase("manifests/stable/1.json")]
    [TestCase("manifests/test.json")]
    [TestCase("manifests/keys.json")]
    public void UnregisteredDocumentIsFound(string key)
    {
        this.PlantForeignDocument(key);

        Assert.That(this.Audit(this.Fixture.Store), Is.EqualTo(4));
        Assert.That(this.Fixture.Console.Text, Does.Contain(key + " is not in the register"));
    }

    /// <summary>The served site is audited too, probing above the newest sequence.</summary>
    [Test]
    public async Task ServedSiteIsAuditedAsync()
    {
        await using var cdn = await FakeCdnServer.StartAsync(this.Fixture.Store).ConfigureAwait(false);
        Assert.That(await Task.Run(() => this.Audit(cdn.BaseUrl.AbsoluteUri)).ConfigureAwait(false), Is.Zero, this.Fixture.Console.Text);

        this.PlantForeignDocument("manifests/stable/7.json");

        Assert.That(await Task.Run(() => this.Audit(cdn.BaseUrl.AbsoluteUri)).ConfigureAwait(false), Is.EqualTo(4));
    }

    /// <summary>A registered channel which disappeared is reported.</summary>
    [Test]
    public void MissingManifestIsReported()
    {
        File.Delete(Path.Combine(this.Fixture.Store, "manifests", "stable.json"));

        Assert.That(this.Audit(this.Fixture.Store), Is.EqualTo(4));
    }

    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private int Audit(string site) => this.Fixture.Run("audit", "--site", site, "--releases", this.Fixture.Releases);

    // A well signed document which the register does not know: what a stolen key would produce.
    private void PlantForeignDocument(string key)
    {
        var envelope = key.EndsWith("keys.json", StringComparison.Ordinal)
            ? new KeysBuilder { Version = 50 }.BuildEnvelope()
            : new ManifestBuilder { Sequence = 99 }.BuildEnvelope();
        File.WriteAllBytes(Path.Combine(this.Fixture.Store, key), envelope);
    }
}
