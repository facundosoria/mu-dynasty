// <copyright file="PublishFilter.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Filtering;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Publisher.Rules;

/// <summary>Sorts every file of a version into published or excluded.</summary>
internal static class PublishFilter
{
    private const int MaxListedFiles = 50;

    /// <summary>Applies the rules to a version folder.</summary>
    /// <param name="source">The version folder.</param>
    /// <param name="rules">The rules.</param>
    /// <returns>The published files, ordered by path.</returns>
    public static IReadOnlyList<SourceFile> Apply(string source, PublishRules rules)
    {
        var include = rules.Include.Select(PathGlob.Parse).ToList();
        var exclude = rules.Exclude.Select(PathGlob.Parse).ToList();
        var published = new List<SourceFile>();
        var unclassified = new List<string>();
        var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0, IgnoreInaccessible = false };
        foreach (var entry in new DirectoryInfo(source).EnumerateFileSystemInfos("*", options))
        {
            var relative = Path.GetRelativePath(source, entry.FullName).Replace(Path.DirectorySeparatorChar, '/');

            // A link could pull files from outside the version into the publication.
            if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                throw PublisherException.Rejected($"The version contains a link or junction: {relative}");
            }

            if (entry is not FileInfo || exclude.Any(glob => glob.IsMatch(relative)))
            {
                continue;
            }

            if (!include.Any(glob => glob.IsMatch(relative)))
            {
                unclassified.Add(relative);
                continue;
            }

            if (!ManifestPath.TryCreate(relative, out var path, out var rejection))
            {
                throw PublisherException.Rejected($"A launcher would reject the path ({rejection}): {relative}");
            }

            published.Add(new SourceFile(path, entry.FullName));
        }

        if (unclassified.Count > 0)
        {
            unclassified.Sort(StringComparer.Ordinal);
            var more = unclassified.Count > MaxListedFiles ? $"\n  and {unclassified.Count - MaxListedFiles} more" : string.Empty;
            throw PublisherException.Rejected(
                $"{unclassified.Count} files match neither include nor exclude of the rules:\n  "
                + string.Join("\n  ", unclassified.Take(MaxListedFiles)) + more);
        }

        published.Sort((first, second) => string.CompareOrdinal(first.Path.Value, second.Path.Value));
        return published;
    }
}
