// <copyright file="ListedFileMatches.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>
/// Collects the files on disk which carry the name of a manifest file. Names are compared without case, but a
/// folder can be made case-sensitive, so that several files carry the same name. Only one of them is the listed
/// file: the one with the spelling of the manifest.
/// </summary>
internal sealed class ListedFileMatches
{
    private readonly ClientManifest _manifest;
    private readonly Dictionary<ManifestPath, List<string>> _spellings = [];

    /// <summary>Initializes a new instance of the <see cref="ListedFileMatches"/> class.</summary>
    /// <param name="manifest">The manifest.</param>
    public ListedFileMatches(ClientManifest manifest)
    {
        this._manifest = manifest;
    }

    /// <summary>Remembers a file if the manifest lists its name.</summary>
    /// <param name="relativePath">The path on disk, relative to the game folder.</param>
    /// <returns>Whether the name is listed. Whether the file counts is only known by <see cref="Impostors"/>.</returns>
    public bool TryAdd(string relativePath)
    {
        if (!ManifestPath.TryCreate(relativePath, out var path, out _)
            || !this._manifest.FilesByPath.TryGetValue(path, out var file))
        {
            return false;
        }

        if (!this._spellings.TryGetValue(file.Path, out var spellings))
        {
            spellings = [];
            this._spellings.Add(file.Path, spellings);
        }

        spellings.Add(relativePath);
        return true;
    }

    /// <summary>
    /// Gets the added files which are not the listed file after all. A single match counts whatever its case.
    /// Of several matches only the exact spelling counts, and none if no spelling is exact.
    /// </summary>
    /// <returns>The paths on disk.</returns>
    public IEnumerable<string> Impostors()
        => this._spellings
            .Where(match => match.Value.Count > 1)
            .SelectMany(match => match.Value.Where(spelling => !string.Equals(spelling, match.Key.Value, StringComparison.Ordinal)));
}
