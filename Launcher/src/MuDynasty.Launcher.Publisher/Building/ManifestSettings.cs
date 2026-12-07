// <copyright file="ManifestSettings.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Building;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Publisher.Rules;

/// <summary>Everything of a manifest except its files and packs.</summary>
internal sealed record ManifestSettings
{
    /// <summary>Gets the channel.</summary>
    public required ManifestChannel Channel { get; init; }

    /// <summary>Gets the client version.</summary>
    public required string Version { get; init; }

    /// <summary>Gets the sequence.</summary>
    public required long Sequence { get; init; }

    /// <summary>Gets the publication time.</summary>
    public required DateTimeOffset PublishedAt { get; init; }

    /// <summary>Gets the expiration.</summary>
    public required DateTimeOffset ExpiresAt { get; init; }

    /// <summary>Gets the oldest launcher which may use the manifest.</summary>
    public required string MinLauncherVersion { get; init; }

    /// <summary>Gets the game server.</summary>
    public required ServerEndpoint Server { get; init; }

    /// <summary>Gets the entry program.</summary>
    public required string Entry { get; init; }

    /// <summary>Gets the user folder of the client.</summary>
    public required string UserFolderName { get; init; }

    /// <summary>Gets the protocol version of the client, or null.</summary>
    public string? ProtocolVersion { get; init; }

    /// <summary>Gets the addresses of the packs.</summary>
    public required IReadOnlyList<string> BaseUrls { get; init; }

    /// <summary>Gets the integrity rules.</summary>
    public required PublishRules.IntegritySection Integrity { get; init; }

    /// <summary>Gets the full package, or null.</summary>
    public FullPackageInfo? FullPackage { get; init; }

    /// <summary>Gets the launcher release, or null.</summary>
    public LauncherReleaseInfo? Launcher { get; init; }
}
