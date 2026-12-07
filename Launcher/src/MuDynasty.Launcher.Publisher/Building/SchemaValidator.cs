// <copyright file="SchemaValidator.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Building;

using System.Text.Json;
using Json.Schema;

/// <summary>Validates documents against the embedded schemas, the contract of the publisher.</summary>
internal static class SchemaValidator
{
    /// <summary>The manifest schema.</summary>
    public const string Manifest = "contracts/manifest.schema.json";

    /// <summary>The keys schema.</summary>
    public const string Keys = "contracts/keys.schema.json";

    private const int MaxListedErrors = 10;

    // A schema registers its id when it is loaded, so each one is loaded once.
    private static readonly Lazy<JsonSchema> ManifestSchema = new(() => Load(Manifest));

    private static readonly Lazy<JsonSchema> KeysSchema = new(() => Load(Keys));

    /// <summary>The problems of a document.</summary>
    /// <param name="name">The schema: <see cref="Manifest"/> or <see cref="Keys"/>.</param>
    /// <param name="payload">The document.</param>
    /// <returns>The problems; empty when the document is valid.</returns>
    public static IReadOnlyList<string> Validate(string name, byte[] payload)
    {
        var schema = name == Manifest ? ManifestSchema.Value : KeysSchema.Value;
        using var document = JsonDocument.Parse(payload);
        var result = schema.Evaluate(document.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
        if (result.IsValid)
        {
            return [];
        }

        var failed = (result.Details ?? []).Where(detail => detail.Errors is not null).ToList();

        // The alternatives of a "oneOf" or "not" report errors even when the document is right there, so they
        // are only shown when nothing else explains the failure.
        var direct = failed.Where(detail => !IsAlternative(detail.EvaluationPath.ToString())).ToList();
        return (direct.Count > 0 ? direct : failed)
            .Select(detail => $"{detail.InstanceLocation}: {string.Join(", ", detail.Errors!.Values)}")
            .Take(MaxListedErrors)
            .DefaultIfEmpty("The document does not match the schema.")
            .ToList();
    }

    private static bool IsAlternative(string path)
        => path.Contains("/oneOf/", StringComparison.Ordinal)
            || path.Contains("/anyOf/", StringComparison.Ordinal)
            || path.Contains("/not/", StringComparison.Ordinal);

    private static JsonSchema Load(string name)
    {
        using var stream = typeof(SchemaValidator).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The schema '{name}' is not embedded.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return JsonSchema.FromText(reader.ReadToEnd());
    }
}
