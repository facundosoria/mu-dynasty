// <copyright file="IExtraFileInspector.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Storage;

/// <summary>Finds the files of the game folder which the manifest does not list.</summary>
public interface IExtraFileInspector
{
    /// <summary>Inspects the game folder.</summary>
    /// <param name="layout">The installation.</param>
    /// <param name="manifest">The manifest.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The extra files.</returns>
    /// <remarks>
    /// Walks the game folder without following reparse points. Classification order (first hit wins):
    /// ReparsePoint / AlternateDataStream / DllRedirection → Block; allowedExtraFiles → Ignore;
    /// blockedExtraPatterns → Block (BlockedPattern); "MZ" header → Block (PortableExecutable);
    /// quarantineExtraPatterns → Quarantine (UnlistedData); anything else → Warn (Unknown).
    /// Files of the manifest are not extra, but their alternate data streams are.
    /// </remarks>
    ValueTask<IReadOnlyList<ExtraFileFinding>> InspectAsync(
        InstallLayout layout, VerifiedManifest manifest, CancellationToken cancellationToken);
}
