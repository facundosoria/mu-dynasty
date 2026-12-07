// <copyright file="LocalIndex.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>What is installed in the game folder.</summary>
/// <param name="Sequence">The sequence of the installed manifest.</param>
/// <param name="Version">The installed version.</param>
/// <param name="ManifestPayloadSha256">The payload hash of the installed manifest.</param>
/// <param name="Files">The installed files.</param>
public sealed record LocalIndex(
    long Sequence,
    string Version,
    Sha256Hash ManifestPayloadSha256,
    IReadOnlyDictionary<ManifestPath, LocalFileRecord> Files);
