// <copyright file="KeysCommandTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Commands;

using System.Text.Json.Nodes;
using MuDynasty.Launcher.Publisher.Tests.Support;
using MuDynasty.Launcher.TestKit;

/// <summary><c>mud-publish keys</c>.</summary>
[TestFixture]
public class KeysCommandTests : PublisherTestBase
{
    /// <summary>The signed document is stored and registered.</summary>
    [Test]
    public void KeysAreSignedStoredAndRegistered()
    {
        Assert.That(this.Fixture.PublishKeys(3), Is.Zero, this.Fixture.Console.Text);

        var line = JsonNode.Parse(File.ReadAllLines(Path.Combine(this.Fixture.Releases, "keys.log")).Single())!;
        Assert.That(line["sequence"]!.GetValue<long>(), Is.EqualTo(3));
        Assert.That(line["keyIds"]![0]!.GetValue<string>(), Is.EqualTo("test-root-1"));
        Assert.That(File.Exists(Path.Combine(this.Fixture.Store, "manifests", "keys.json")), Is.True);
        Assert.That(this.Fixture.Console.Prompts, Has.Count.EqualTo(1));
    }

    /// <summary>A version which is not greater than the published one is not uploaded.</summary>
    /// <param name="version">The new version.</param>
    [TestCase(4)]
    [TestCase(3)]
    public void LowerVersionIsNotUploaded(long version)
    {
        this.Fixture.PublishKeys(4);
        var published = this.Fixture.ReadStore("manifests/keys.json");

        Assert.That(this.Fixture.PublishKeys(version), Is.EqualTo(2));
        Assert.That(this.Fixture.ReadStore("manifests/keys.json"), Is.EqualTo(published));
    }

    /// <summary>The register protects the version even when the folder is lost.</summary>
    [Test]
    public void LowerVersionThanTheRegisterIsRefused()
    {
        this.Fixture.PublishKeys(4);
        Directory.Delete(this.Fixture.Store, recursive: true);

        Assert.That(this.Fixture.PublishKeys(2), Is.EqualTo(2));
    }

    /// <summary>A revocation and a minimum sequence are never undone.</summary>
    /// <param name="undo">What the new document tries to undo.</param>
    [TestCase("revocation")]
    [TestCase("minimum")]
    public void IncidentAnswersAreNotUndone(string undo)
    {
        this.Fixture.PublishKeys(1, input => input["minimumManifestSequence"]!["stable"] = 9);

        var code = this.Fixture.PublishKeys(2, input =>
        {
            input["minimumManifestSequence"]!["stable"] = undo == "minimum" ? 8 : 9;
            if (undo == "revocation")
            {
                input["revoked"] = new JsonArray();
            }
        });

        Assert.That(code, Is.EqualTo(2), this.Fixture.Console.Text);
    }

    /// <summary>An expired document can be replaced.</summary>
    [Test]
    public void ExpiredDocumentIsReplaced()
    {
        this.Fixture.PublishKeys(1);
        this.Fixture.Time.Advance(TimeSpan.FromDays(400));

        var code = this.Fixture.PublishKeys(
            2,
            input => input["expiresAt"] = TestClock.Format(this.Fixture.Time.GetUtcNow().AddDays(30)));

        Assert.That(code, Is.Zero, this.Fixture.Console.Text);
    }

    /// <summary>Only a trusted root signs.</summary>
    [Test]
    public void OnlyARootSigns()
    {
        this.Fixture.WriteKeysInput();

        var code = this.Fixture.Run(
        [
            "keys", "--input", this.Fixture.KeysInputPath, "--root-key", this.Fixture.KeyPath(TestKeys.PubStable),
            "--root-key-id", TestKeys.PubStable.KeyId, "--store", this.Fixture.Store, "--releases", this.Fixture.Releases,
        ]);

        Assert.That(code, Is.EqualTo(4));
        Assert.That(Directory.Exists(this.Fixture.Store), Is.False);
    }

    /// <summary>A key with both signing roles is refused.</summary>
    [Test]
    public void BothSigningRolesAreRefused()
    {
        var code = this.Fixture.PublishKeys(
            mutate: input => input["keys"]![0]!["roles"] = new JsonArray("client", "executables"));

        Assert.That(code, Is.EqualTo(4));
        Assert.That(File.Exists(Path.Combine(this.Fixture.Releases, "keys.log")), Is.False);
    }

    /// <summary>A dry run writes nothing.</summary>
    [Test]
    public void DryRunWritesNothing()
    {
        this.Fixture.WriteKeysInput();

        var code = this.Fixture.Run(
        [
            "keys", "--input", this.Fixture.KeysInputPath, "--root-key", this.Fixture.KeyPath(TestKeys.Root2),
            "--root-key-id", TestKeys.Root2.KeyId, "--store", this.Fixture.Store, "--releases", this.Fixture.Releases, "--dry-run",
        ]);

        Assert.That(code, Is.Zero, this.Fixture.Console.Text);
        Assert.That(Directory.Exists(this.Fixture.Store), Is.False);
        Assert.That(Directory.Exists(this.Fixture.Releases), Is.False);
    }

    /// <summary>The example input of the repository is accepted once it holds real public keys.</summary>
    [Test]
    public void ExampleInputWorks()
    {
        var text = File.ReadAllText(Path.Combine(RepositoryPaths.LauncherRoot, "publish", "keys-input.example.json"));
        foreach (var (id, key) in new[]
        {
            ("pub-stable-2026", TestKeys.PubStable), ("pub-test-2026", TestKeys.PubTest), ("exec-2026", TestKeys.Exec),
        })
        {
            text = text.Replace($"<base64 of {id}.pub>", Convert.ToBase64String(key.PublicKey.Span), StringComparison.Ordinal);
        }

        File.WriteAllText(this.Fixture.KeysInputPath, text);

        var code = this.Fixture.Run(
        [
            "keys", "--input", this.Fixture.KeysInputPath, "--root-key", this.Fixture.KeyPath(TestKeys.Root1),
            "--root-key-id", TestKeys.Root1.KeyId, "--store", this.Fixture.Store, "--releases", this.Fixture.Releases,
        ]);

        Assert.That(code, Is.Zero, this.Fixture.Console.Text);
    }

    /// <summary>A roots file replaces the compiled roots.</summary>
    [Test]
    public void RootsComeFromTheNamedFile()
    {
        var roots = Path.Combine(this.Fixture.Root, "roots.json");
        File.WriteAllText(roots, $$"""{ "test-root-2": "{{Convert.ToBase64String(TestKeys.Root2.PublicKey.Span)}}" }""");
        this.Fixture.WriteKeysInput();

        var code = this.Fixture.Run(
        [
            "keys", "--input", this.Fixture.KeysInputPath, "--root-key", this.Fixture.KeyPath(TestKeys.Root1),
            "--root-key-id", TestKeys.Root1.KeyId, "--store", this.Fixture.Store, "--releases", this.Fixture.Releases,
            "--roots", roots,
        ]);

        Assert.That(code, Is.EqualTo(4));
    }
}
