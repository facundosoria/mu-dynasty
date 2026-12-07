// <copyright file="UpdatePlan.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Planning;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Storage;

/// <summary>What has to change to reach the target version.</summary>
/// <param name="Target">The target manifest.</param>
/// <param name="ToFetch">The missing or modified files, executables last.</param>
/// <param name="ToDelete">The files of the previous index which are not in the target.</param>
/// <param name="Unchanged">The records of the files which stay.</param>
/// <param name="FetchPackedBytes">The bytes to download.</param>
/// <param name="FetchFinalBytes">The bytes of the fetched files.</param>
public sealed record UpdatePlan(
    VerifiedManifest Target,
    IReadOnlyList<ManifestFile> ToFetch,
    IReadOnlyList<ManifestPath> ToDelete,
    IReadOnlyDictionary<ManifestPath, LocalFileRecord> Unchanged,
    long FetchPackedBytes,
    long FetchFinalBytes)
{
    /// <summary>Gets a value indicating whether there is nothing to do.</summary>
    public bool IsEmpty => this.ToFetch.Count == 0 && this.ToDelete.Count == 0;

    /// <summary>
    /// Gets the number of <see cref="ToFetch"/> entries which were installed before: modified files, and missing
    /// files which the previous index lists.
    /// The planner sets it, because it cannot be derived from the other values.
    /// </summary>
    public int RepairedCount { get; init; }
}
