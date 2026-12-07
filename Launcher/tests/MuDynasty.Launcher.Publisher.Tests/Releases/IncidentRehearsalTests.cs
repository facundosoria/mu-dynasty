// <copyright file="IncidentRehearsalTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Releases;

using System.Text.Json.Nodes;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Publisher.Tests.Support;
using MuDynasty.Launcher.TestKit;

/// <summary>
/// The rehearsal of <c>docs/runbook-incidentes.md</c>: a publishing key is stolen, a root revokes it and the
/// players recover without installing anything.
/// </summary>
[TestFixture]
public class IncidentRehearsalTests : PublisherTestBase
{
    /// <summary>Revoking a stolen key, end to end, against the fake CDN.</summary>
    [Test]
    [Explicit("The rehearsal of the incident runbook; run it before the first public release.")]
    public async Task RevokingAStolenKeyAsync()
    {
        Assert.That(this.Fixture.PublishKeys(1), Is.Zero);
        this.Fixture.Publish();
        await using var cdn = await FakeCdnServer.StartAsync(this.Fixture.Store).ConfigureAwait(false);
        using var client = new HttpClient();
        var oldKeys = await ReadKeysAsync(client, cdn, 0).ConfigureAwait(false);
        var stolen = await client.GetByteArrayAsync(cdn.UrlOf("manifests/stable.json")).ConfigureAwait(false);

        // Step 1: a root revokes the key and cuts every manifest signed so far.
        var code = this.Fixture.PublishKeys(2, input =>
        {
            var keys = input["keys"]!.AsArray();
            keys.Remove(keys.Single(key => key!["keyId"]!.GetValue<string>() == TestKeys.PubStable.KeyId));
            input["revoked"] = new JsonArray(TestKeys.PubStable.KeyId, TestKeys.PubRevoked.KeyId);
            input["minimumManifestSequence"]!["stable"] = 2;
        });
        Assert.That(code, Is.Zero, this.Fixture.Console.Text);
        var newKeys = await ReadKeysAsync(client, cdn, oldKeys.Document.Version).ConfigureAwait(false);
        var rejected = Assert.Throws<ManifestRejectedException>(() => Read(stolen, newKeys))!;
        Assert.That(rejected.Reason, Is.EqualTo(ManifestRejectionReason.KeyRevoked));

        // The revoked key signs nothing any more, and the old manifest needs --discard-previous.
        Assert.That(this.Fixture.Run([.. this.Fixture.PublishArguments("1.0.1")]), Is.EqualTo(4));
        var arguments = this.Fixture.PublishArguments("1.0.1", key: TestKeys.PubStableNext);
        Assert.That(this.Fixture.Run([.. arguments]), Is.EqualTo(4));

        // Step 3: the current version is published again with the new key.
        Assert.That(this.Fixture.Run([.. arguments, "--discard-previous"]), Is.Zero, this.Fixture.Console.Text);
        var manifest = Read(await client.GetByteArrayAsync(cdn.UrlOf("manifests/stable.json")).ConfigureAwait(false), newKeys);
        Assert.That(manifest.Sequence, Is.EqualTo(2));
        this.Fixture.Download(manifest);

        // Step 4: the audit passes, and the old keys document is refused as a rollback.
        Assert.That(
            await Task.Run(() => this.Fixture.Run("audit", "--site", cdn.BaseUrl.AbsoluteUri, "--releases", this.Fixture.Releases)).ConfigureAwait(false),
            Is.Zero,
            this.Fixture.Console.Text);
        var rollback = Assert.ThrowsAsync<KeysRejectedException>(async () =>
        {
            var current = await ReadKeysAsync(client, cdn, 3).ConfigureAwait(false);
            Assert.Fail($"Version {current.Document.Version} was accepted.");
        })!;
        Assert.That(rollback.Reason, Is.EqualTo(KeysRejectionReason.VersionRollback));
    }

    private static async Task<VerifiedKeys> ReadKeysAsync(HttpClient client, FakeCdnServer cdn, long minimumVersion)
        => KeysReaderFactory.Create(TestKeys.RootRing, new LauncherLimits()).Read(
            await client.GetByteArrayAsync(cdn.UrlOf("manifests/keys.json")).ConfigureAwait(false),
            new KeysReadOptions(minimumVersion, TestClock.Now, TestClock.Tolerance));

    private static ClientManifest Read(byte[] envelope, VerifiedKeys keys)
        => ManifestReaderFactory.Create(TestKeys.RootRing, new LauncherLimits())
            .Read(envelope, new ManifestReadOptions(ManifestChannel.Stable, 0, TestClock.Now, TestClock.Tolerance), keys)
            .Manifest;
}
