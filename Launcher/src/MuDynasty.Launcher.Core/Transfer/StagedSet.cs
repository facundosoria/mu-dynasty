// <copyright file="StagedSet.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>Verified final files in cache\staged, by manifest path.</summary>
/// <param name="FullPaths">The staged file of each manifest path.</param>
public sealed record StagedSet(IReadOnlyDictionary<ManifestPath, string> FullPaths);
