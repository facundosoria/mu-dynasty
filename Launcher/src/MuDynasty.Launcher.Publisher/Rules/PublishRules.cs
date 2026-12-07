// <copyright file="PublishRules.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Rules;

using System.Text.Json;
using System.Text.Json.Serialization;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;

/// <summary>What is published and how it is treated: <c>publish/publish-rules.json</c>.</summary>
internal sealed class PublishRules
{
    /// <summary>The rules file used when none is named.</summary>
    public const string DefaultPath = "Launcher/publish/publish-rules.json";

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
    };

    /// <summary>Gets the name of the user folder of the client, also the root folder of the full package.</summary>
    public required string UserFolderName { get; init; }

    /// <summary>Gets the program which the launcher starts.</summary>
    public required string Entry { get; init; }

    /// <summary>Gets the globs of the published files.</summary>
    public required IReadOnlyList<string> Include { get; init; }

    /// <summary>Gets the globs of the files which are never published. They win over <see cref="Include"/>.</summary>
    public required IReadOnlyList<string> Exclude { get; init; }

    /// <summary>Gets the globs of the data which is checked on every start.</summary>
    public required IReadOnlyList<string> Critical { get; init; }

    /// <summary>Gets the integrity block of the manifest.</summary>
    public required IntegritySection Integrity { get; init; }

    /// <summary>Gets the pinned Authenticode publisher. While empty, no Authenticode is required.</summary>
    public AuthenticodeSection Authenticode { get; init; } = new();

    /// <summary>Loads the rules.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The rules.</returns>
    public static PublishRules Load(string path)
    {
        try
        {
            var rules = JsonSerializer.Deserialize<PublishRules>(File.ReadAllBytes(path), Options)
                ?? throw PublisherException.Usage($"The rules file is empty: {path}");

            // Parsed once so that a broken glob is reported before anything is done.
            foreach (var pattern in rules.Include.Concat(rules.Exclude).Concat(rules.Critical))
            {
                PathGlob.Parse(pattern);
            }

            if (!ManifestPath.TryCreate(rules.UserFolderName, out _, out _) || rules.UserFolderName.Contains('/', StringComparison.Ordinal))
            {
                throw PublisherException.Usage("userFolderName is not a safe folder name.");
            }

            return rules;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or FormatException)
        {
            throw PublisherException.Usage($"The rules file cannot be read: {exception.Message}");
        }
    }

    /// <summary>The integrity block as the manifest carries it.</summary>
    internal sealed class IntegritySection
    {
        /// <summary>Gets the extra files which are allowed.</summary>
        public required IReadOnlyList<string> AllowedExtraFiles { get; init; }

        /// <summary>Gets the extra files which block the game.</summary>
        public required IReadOnlyList<string> BlockedExtraPatterns { get; init; }

        /// <summary>Gets the extra files which are moved to quarantine.</summary>
        public required IReadOnlyList<string> QuarantineExtraPatterns { get; init; }

        /// <summary>Gets the programs which may not run next to the game.</summary>
        public required IReadOnlyList<ProcessSection> ProcessBlocklist { get; init; }

        /// <summary>Gets the days between two full checks.</summary>
        public required int FullCheckIntervalDays { get; init; }
    }

    /// <summary>One blocked process: an image name or a window title.</summary>
    internal sealed class ProcessSection
    {
        /// <summary>Gets the image name.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Image { get; init; }

        /// <summary>Gets the window title.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? WindowTitle { get; init; }
    }

    /// <summary>The Authenticode setting.</summary>
    internal sealed class AuthenticodeSection
    {
        /// <summary>Gets the accepted publishers.</summary>
        public IReadOnlyList<PinnedPublisher> Publishers { get; init; } = [];
    }
}
