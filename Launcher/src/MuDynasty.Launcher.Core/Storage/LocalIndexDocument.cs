// <copyright file="LocalIndexDocument.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>The JSON form of a <see cref="LocalIndex"/>.</summary>
/// <param name="Sequence">The sequence of the installed manifest.</param>
/// <param name="Version">The installed version.</param>
/// <param name="ManifestPayloadSha256">The payload hash of the installed manifest.</param>
/// <param name="Files">The installed files.</param>
internal sealed record LocalIndexDocument(
    long Sequence,
    string Version,
    string ManifestPayloadSha256,
    IReadOnlyList<LocalFileDocument> Files)
{
    /// <summary>Creates the JSON form of an index.</summary>
    /// <param name="index">The index.</param>
    /// <returns>The document.</returns>
    public static LocalIndexDocument From(LocalIndex index)
    {
        var files = index.Files
            .OrderBy(entry => entry.Key.Value, StringComparer.OrdinalIgnoreCase)
            .Select(entry => new LocalFileDocument(entry.Key.Value, entry.Value.Size, entry.Value.LastWriteTimeUtc, entry.Value.Sha256.ToString()))
            .ToList();
        return new LocalIndexDocument(index.Sequence, index.Version, index.ManifestPayloadSha256.ToString(), files);
    }

    /// <summary>Validates the document and turns it into an index.</summary>
    /// <returns>The index.</returns>
    /// <exception cref="FormatException">When a hash or path is invalid, or a path appears twice.</exception>
    public LocalIndex ToIndex()
    {
        var files = new Dictionary<ManifestPath, LocalFileRecord>(this.Files.Count);
        foreach (var file in this.Files)
        {
            if (file is null
                || !ManifestPath.TryCreate(file.Path, out var path, out _)
                || !files.TryAdd(path, new LocalFileRecord(file.Size, file.LastWriteTimeUtc.ToUniversalTime(), Sha256Hash.Parse(file.Sha256))))
            {
                throw new FormatException("The index has an invalid file entry.");
            }
        }

        return new LocalIndex(this.Sequence, this.Version, Sha256Hash.Parse(this.ManifestPayloadSha256), files);
    }
}
