// <copyright file="SourceFile.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Filtering;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>A file which will be published.</summary>
/// <param name="Path">Its path in the manifest.</param>
/// <param name="FullPath">Where it is in the version folder, which is only read.</param>
/// <param name="Replacement">The content which is published instead of the one on disk, or null.</param>
internal sealed record SourceFile(ManifestPath Path, string FullPath, byte[]? Replacement = null)
{
    /// <summary>Reads the content which is published.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The content.</returns>
    public async Task<byte[]> ReadAsync(CancellationToken cancellationToken)
        => this.Replacement ?? await File.ReadAllBytesAsync(this.FullPath, cancellationToken).ConfigureAwait(false);
}
