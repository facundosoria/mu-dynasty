// <copyright file="PreparedFile.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Building;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Publisher.Filtering;

/// <summary>A published file with its size, hash and kind.</summary>
/// <param name="Source">Where its content comes from.</param>
/// <param name="Size">The size.</param>
/// <param name="Sha256">The hash.</param>
/// <param name="Kind">How the launcher treats it.</param>
internal sealed record PreparedFile(SourceFile Source, long Size, Sha256Hash Sha256, FileKind Kind)
{
    /// <summary>Gets the path in the manifest.</summary>
    public ManifestPath Path => this.Source.Path;
}
