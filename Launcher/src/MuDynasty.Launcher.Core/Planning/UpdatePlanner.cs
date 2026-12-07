// <copyright file="UpdatePlanner.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Planning;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Scanning;
using MuDynasty.Launcher.Core.Storage;

/// <summary>Turns a scan into a plan, without touching any file.</summary>
internal sealed class UpdatePlanner : IUpdatePlanner
{
    /// <inheritdoc />
    public UpdatePlan CreatePlan(VerifiedManifest target, LocalIndex? current, ScanReport scan)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(scan);

        var changed = scan.Findings.Where(finding => finding.State != FileState.Ok).ToList();

        // Executables come last; the order of the manifest stays otherwise.
        var toFetch = changed
            .Select(finding => finding.File)
            .OrderBy(file => file.Kind == FileKind.Executable)
            .ToList();
        var toDelete = (current?.Files.Keys ?? [])
            .Where(path => !target.Manifest.FilesByPath.ContainsKey(path))
            .OrderBy(path => path.Value, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new UpdatePlan(
            target,
            toFetch,
            toDelete,
            scan.Observed,
            toFetch.DistinctBy(file => file.Object.PackedSha256).Sum(file => file.Object.PackedSize),
            toFetch.Sum(file => file.Size))
        {
            // A missing file which the index knows was installed and is gone; one which it does not know is new.
            RepairedCount = changed.Count(finding => finding.State == FileState.Modified
                || (finding.State == FileState.Missing && current?.Files.ContainsKey(finding.File.Path) == true)),
        };
    }
}
