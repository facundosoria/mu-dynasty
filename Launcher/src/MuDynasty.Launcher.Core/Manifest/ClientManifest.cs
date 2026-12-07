// <copyright file="ClientManifest.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

using System.Runtime.CompilerServices;

/// <summary>The description of one client version.</summary>
/// <param name="Schema">The major version of the manifest contract.</param>
/// <param name="Product">The product name.</param>
/// <param name="Channel">The distribution channel.</param>
/// <param name="Version">The client version.</param>
/// <param name="Sequence">A number which only grows with every publication.</param>
/// <param name="PublishedAt">When the manifest was published.</param>
/// <param name="ExpiresAt">When the manifest stops being valid.</param>
/// <param name="MinLauncherVersion">The oldest launcher which may use the manifest.</param>
/// <param name="Server">The game server.</param>
/// <param name="Client">How the client is started.</param>
/// <param name="BaseUrls">The mirrors of the packs; a pack URL is a base URL followed by the pack hash.</param>
/// <param name="Packs">The packs which contain the objects of the files.</param>
/// <param name="Files">The files of the game folder.</param>
/// <param name="Integrity">The integrity rules.</param>
/// <param name="FullPackage">The archive with the whole client, if offered.</param>
/// <param name="Launcher">The current launcher release, if announced.</param>
public sealed record ClientManifest(
    int Schema,
    string Product,
    ManifestChannel Channel,
    string Version,
    long Sequence,
    DateTimeOffset PublishedAt,
    DateTimeOffset ExpiresAt,
    string MinLauncherVersion,
    ServerEndpoint Server,
    ClientInfo Client,
    IReadOnlyList<Uri> BaseUrls,
    IReadOnlyList<ManifestPack> Packs,
    IReadOnlyList<ManifestFile> Files,
    IntegrityPolicy Integrity,
    FullPackageInfo? FullPackage,
    LauncherReleaseInfo? Launcher)
{
    // Keyed by the file list, so that the cache is not part of the record equality and never goes stale after "with".
    private static readonly ConditionalWeakTable<IReadOnlyList<ManifestFile>, Dictionary<ManifestPath, ManifestFile>> Indexes = new();

    /// <summary>Gets the files by path (case-insensitive). Built once.</summary>
    public IReadOnlyDictionary<ManifestPath, ManifestFile> FilesByPath
        => Indexes.GetValue(this.Files, static files => files.ToDictionary(file => file.Path));
}
