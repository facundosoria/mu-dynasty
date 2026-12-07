// <copyright file="BuildInfo.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Gate;

using System.Text.Json;

/// <summary>The part of <c>build.json</c> which the gate looks at.</summary>
/// <param name="Preset">The CMake preset.</param>
/// <param name="Configuration">The configuration.</param>
/// <param name="SourceDirty">Whether the tree had uncommitted changes.</param>
/// <param name="SourceCommit">The commit.</param>
internal sealed record BuildInfo(string? Preset, string? Configuration, bool? SourceDirty, string? SourceCommit)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    /// <summary>Reads <c>build.json</c> of a version folder.</summary>
    /// <param name="source">The version folder.</param>
    /// <returns>The information.</returns>
    public static BuildInfo Load(string source)
    {
        var path = Path.Combine(source, "build.json");
        try
        {
            // Windows PowerShell writes the file with a byte order mark, which the text reader removes.
            return JsonSerializer.Deserialize<BuildInfo>(File.ReadAllText(path), Options)
                ?? throw PublisherException.Rejected("build.json is empty.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            throw PublisherException.Rejected($"build.json cannot be read: {exception.Message}");
        }
    }
}
