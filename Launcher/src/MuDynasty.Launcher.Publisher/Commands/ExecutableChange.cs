// <copyright file="ExecutableChange.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Commands;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Publisher.Building;

/// <summary>A program which a publication adds, changes or removes.</summary>
/// <param name="Path">The path.</param>
/// <param name="OldHash">The published hash, or null for a new program.</param>
/// <param name="NewHash">The new hash, or null for a removed program.</param>
/// <param name="Size">The new size; zero for a removed program.</param>
internal sealed record ExecutableChange(string Path, Sha256Hash? OldHash, Sha256Hash? NewHash, long Size)
{
    /// <summary>The programs which differ from the published manifest.</summary>
    /// <param name="files">The new files.</param>
    /// <param name="previous">The published manifest, or null.</param>
    /// <returns>The changes, ordered by path.</returns>
    public static IReadOnlyList<ExecutableChange> Compare(IReadOnlyList<PreparedFile> files, ClientManifest? previous)
    {
        var old = (previous?.Files ?? [])
            .Where(file => file.Kind == FileKind.Executable)
            .ToDictionary(file => file.Path);
        var changes = new List<ExecutableChange>();
        foreach (var file in files.Where(file => file.Kind == FileKind.Executable))
        {
            var found = old.Remove(file.Path, out var before);
            if (!found || before!.Sha256 != file.Sha256)
            {
                changes.Add(new ExecutableChange(file.Path.Value, before?.Sha256, file.Sha256, file.Size));
            }
        }

        changes.AddRange(old.Values.Select(file => new ExecutableChange(file.Path.Value, file.Sha256, null, 0)));
        return [.. changes.OrderBy(change => change.Path, StringComparer.Ordinal)];
    }

    /// <summary>Prints the changes.</summary>
    /// <param name="output">Where to print.</param>
    /// <param name="changes">The changes.</param>
    public static void Print(TextWriter output, IReadOnlyList<ExecutableChange> changes)
    {
        output.WriteLine($"Executables which change: {changes.Count}");
        foreach (var change in changes)
        {
            output.WriteLine($"  {change.Path} ({change.Size} bytes)");
            output.WriteLine($"    old {change.OldHash?.ToString() ?? "(new file)"}");
            output.WriteLine($"    new {change.NewHash?.ToString() ?? "(removed)"}");
        }
    }
}
