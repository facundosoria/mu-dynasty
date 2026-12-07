// <copyright file="SchemaValidatorTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Publishing;

using System.Text.Json.Nodes;
using MuDynasty.Launcher.Publisher.Building;
using MuDynasty.Launcher.TestKit;

/// <summary>The messages of the schema validation.</summary>
[TestFixture]
public class SchemaValidatorTests
{
    /// <summary>Only the broken field is reported, not the unused alternatives of the process rules.</summary>
    [Test]
    public void OnlyTheBrokenFieldIsReported()
    {
        var path = Path.Combine(RepositoryPaths.Contracts, "examples", "manifest.example.json");
        var manifest = JsonNode.Parse(File.ReadAllBytes(path))!;
        Assert.That(SchemaValidator.Validate(SchemaValidator.Manifest, TestJson.Serialize(manifest, "\n")), Is.Empty);
        manifest["server"]!["port"] = 0;

        var problems = SchemaValidator.Validate(SchemaValidator.Manifest, TestJson.Serialize(manifest, "\n"));

        Assert.That(problems, Has.Some.Contains("/server/port"));
        Assert.That(problems, Has.None.Contains("processBlocklist"));
    }

    /// <summary>A process rule which matches no alternative is still reported.</summary>
    [Test]
    public void BrokenProcessRuleIsReported()
    {
        var path = Path.Combine(RepositoryPaths.Contracts, "examples", "manifest.example.json");
        var manifest = JsonNode.Parse(File.ReadAllBytes(path))!;
        manifest["integrity"]!["processBlocklist"] = new JsonArray(new JsonObject { ["other"] = "x" });

        var problems = SchemaValidator.Validate(SchemaValidator.Manifest, TestJson.Serialize(manifest, "\n"));

        Assert.That(problems, Has.Some.Contains("processBlocklist"));
    }
}
