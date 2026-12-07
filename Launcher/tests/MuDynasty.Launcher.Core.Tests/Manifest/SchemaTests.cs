// <copyright file="SchemaTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Manifest;

using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Schema;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks the JSON schemas against the examples and vectors.</summary>
[TestFixture]
public class SchemaTests
{
    private static readonly JsonSchema ManifestSchema = Load("manifest.schema.json");
    private static readonly JsonSchema EnvelopeSchema = Load("envelope.schema.json");
    private static readonly JsonSchema KeysSchema = Load("keys.schema.json");

    /// <summary>The manifest example passes its schema.</summary>
    [Test]
    public void ManifestExamplePassesSchema() => AssertValid(ManifestSchema, Example("manifest.example.json"), true);

    /// <summary>The manifest example is accepted by the reader too.</summary>
    [Test]
    public void ManifestExamplePassesReader()
    {
        var bytes = TestSigner.CreateEnvelope(Example("manifest.example.json"), TestSigningDomain.Manifest, TestKeys.PubStable, TestKeys.Exec);

        var verified = ManifestReaderFactory.Create(TestKeys.RootRing, new LauncherLimits()).Read(
            bytes,
            new ManifestReadOptions(ManifestChannel.Stable, 0, TestClock.Now, TestClock.Tolerance),
            new KeysBuilder { MinimumManifestSequence = { ["stable"] = 1 } }.BuildVerified());

        Assert.That(
            verified.Manifest.Files.Select(file => file.Path.Value),
            Is.EqualTo(new[] { "Main.exe", "MUnique.Client.Library.dll", "Data/Local/Item.bmd" }));
    }

    /// <summary>The keys example passes its schema and the reader.</summary>
    [Test]
    public void KeysExampleIsValid()
    {
        var payload = Example("keys.example.json");
        AssertValid(KeysSchema, payload, true);

        var bytes = TestSigner.CreateEnvelope(payload, TestSigningDomain.Keys, TestKeys.Root1);
        var verified = KeysReaderFactory.Create(TestKeys.RootRing, new LauncherLimits())
            .Read(bytes, new KeysReadOptions(1, TestClock.Now, TestClock.Tolerance));

        Assert.That(verified.Document.Keys, Has.Count.EqualTo(3));
    }

    /// <summary>Every valid vector and every envelope of a vector passes the schemas.</summary>
    [Test]
    public void ValidVectorsPassSchemas()
    {
        using var index = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(RepositoryPaths.Vectors, VectorGenerator.IndexFile)));
        var valid = index.RootElement.GetProperty("vectors").EnumerateArray()
            .Where(vector => vector.GetProperty("expected").GetString() == "valid")
            .ToList();
        Assert.That(valid, Is.Not.Empty);

        foreach (var vector in valid)
        {
            var bytes = File.ReadAllBytes(Path.Combine(RepositoryPaths.Vectors, vector.GetProperty("file").GetString()!));
            var payload = Convert.FromBase64String(JsonNode.Parse(bytes)!["payload"]!.GetValue<string>());
            AssertValid(EnvelopeSchema, bytes, true);
            AssertValid(vector.GetProperty("type").GetString() == "keys" ? KeysSchema : ManifestSchema, payload, true);
        }
    }

    /// <summary>The schema is the contract of the publisher, so it refuses extra fields.</summary>
    /// <param name="location">Where the field is added: the root or an object below it.</param>
    [TestCase("")]
    [TestCase("server")]
    [TestCase("files")]
    public void ExtraFieldFailsSchema(string location)
    {
        var manifest = JsonNode.Parse(Example("manifest.example.json"))!;
        var target = location switch
        {
            "" => manifest,
            "files" => manifest["files"]![0]!["object"]!,
            _ => manifest[location]!,
        };
        target["url"] = "objects/x";

        AssertValid(ManifestSchema, TestJson.Serialize(manifest, "\n"), false);
    }

    /// <summary>A key with both signing roles fails the keys schema.</summary>
    [Test]
    public void KeyWithClientAndExecutablesFailsSchema()
    {
        var keys = JsonNode.Parse(Example("keys.example.json"))!;
        keys["keys"]![0]!["roles"] = new JsonArray("client", "executables");

        AssertValid(KeysSchema, TestJson.Serialize(keys, "\n"), false);
    }

    private static JsonSchema Load(string name) => JsonSchema.FromText(File.ReadAllText(Path.Combine(RepositoryPaths.Contracts, name)));

    private static byte[] Example(string name) => File.ReadAllBytes(Path.Combine(RepositoryPaths.Contracts, "examples", name));

    private static void AssertValid(JsonSchema schema, byte[] json, bool expected)
    {
        using var document = JsonDocument.Parse(json);
        var result = schema.Evaluate(document.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
        var errors = string.Join(
            "; ",
            (result.Details ?? []).Where(detail => detail.Errors is not null)
                .Select(detail => $"{detail.InstanceLocation}: {string.Join(", ", detail.Errors!.Values)}"));
        Assert.That(result.IsValid, Is.EqualTo(expected), errors);
    }
}
