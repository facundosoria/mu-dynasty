// <copyright file="ILauncherWorkflow.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Workflow;

using MuDynasty.Launcher.Core.Integrity;

/// <summary>The only point of contact between the window and the engine.</summary>
public interface ILauncherWorkflow
{
    /// <summary>Raised on the thread pool; the App marshals to the UI thread. Throttled to 10 per second.</summary>
    event EventHandler<LauncherSnapshot>? SnapshotChanged;

    /// <summary>Gets the current snapshot.</summary>
    LauncherSnapshot Current { get; }

    /// <summary>Recover journal → load state → fetch manifest → quick scan → phase.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    Task StartAsync(CancellationToken cancellationToken);

    /// <summary>Does what <see cref="LauncherSnapshot.Action"/> says.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    Task ExecutePrimaryActionAsync(CancellationToken cancellationToken);

    /// <summary>Full scan + repair, whatever the current phase (except Playing/Downloading).</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    Task RepairAsync(CancellationToken cancellationToken);

    /// <summary>Moves every Block/Quarantine finding to quarantine, then re-checks.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    Task IsolateExtraFilesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Deletes the given extra files: isolates them first, removes them from quarantine, then re-checks.
    /// Only findings from the current <see cref="LauncherSnapshot.ExtraFiles"/> are accepted.
    /// </summary>
    /// <param name="findings">The findings the player chose to delete.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    Task DeleteExtraFilesAsync(IReadOnlyList<ExtraFileFinding> findings, CancellationToken cancellationToken);

    /// <summary>Changes the download speed limit.</summary>
    /// <param name="bytesPerSecond">The limit; <see langword="null"/> means no limit.</param>
    void SetBandwidthLimit(long? bytesPerSecond);
}
