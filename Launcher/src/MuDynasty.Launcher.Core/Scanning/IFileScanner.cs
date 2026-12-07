// <copyright file="IFileScanner.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Scanning;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Storage;

/// <summary>Compares the installed files with a manifest.</summary>
public interface IFileScanner
{
    /// <summary>Scans the game folder.</summary>
    /// <param name="manifest">The manifest.</param>
    /// <param name="index">The local index, if there is one.</param>
    /// <param name="mode">How thorough the scan is.</param>
    /// <param name="progress">Receives the progress.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The report.</returns>
    /// <remarks>
    /// Quick: Executable and Critical are hashed; Data compares size and LastWriteTimeUtc with the index,
    /// and a Data file without an index record is hashed. Full: everything is hashed.
    /// Hashing runs with min(Environment.ProcessorCount, 8) workers.
    /// Only manifest files are looked at; extra files belong to Integrity.
    /// </remarks>
    ValueTask<ScanReport> ScanAsync(
        VerifiedManifest manifest,
        LocalIndex? index,
        ScanMode mode,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken);
}
