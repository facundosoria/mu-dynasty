// <copyright file="ScanReport.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Scanning;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Storage;

/// <summary>The result of a scan.</summary>
/// <param name="Mode">How the files were checked.</param>
/// <param name="Findings">One finding per manifest file.</param>
/// <param name="Observed">Fresh records for the files found Ok.</param>
public sealed record ScanReport(
    ScanMode Mode,
    IReadOnlyList<FileFinding> Findings,
    IReadOnlyDictionary<ManifestPath, LocalFileRecord> Observed)
{
    /// <summary>Gets a value indicating whether every file matches the manifest.</summary>
    public bool AllOk => this.Findings.All(finding => finding.State == FileState.Ok);
}
