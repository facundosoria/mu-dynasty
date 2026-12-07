// <copyright file="ILauncherSelfUpdater.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>Replaces the launcher with the release of the signed manifest.</summary>
internal interface ILauncherSelfUpdater
{
    /// <summary>
    /// Gets the manifest, checks, downloads and applies. Never throws, except when cancelled; every refusal is
    /// logged.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>How it ended.</returns>
    Task<LauncherUpdateStatus> UpdateAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The same for an update which is not required: with a manifest which is already verified. After the download it
    /// waits for <paramref name="claimRestart"/>, checks the package again and only then restarts.
    /// </summary>
    /// <param name="manifest">The verified manifest.</param>
    /// <param name="claimRestart">Completes when the launcher may restart, with the latest verified manifest;
    /// <see langword="null"/> postpones the restart.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>How it ended.</returns>
    Task<LauncherUpdateStatus> UpdateQuietlyAsync(
        VerifiedManifest manifest,
        Func<CancellationToken, Task<VerifiedManifest?>> claimRestart,
        CancellationToken cancellationToken);
}
