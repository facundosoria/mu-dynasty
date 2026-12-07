// <copyright file="IUpdateApplier.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Apply;

using MuDynasty.Launcher.Core.Planning;
using MuDynasty.Launcher.Core.Transfer;

/// <summary>Moves verified files into the game folder.</summary>
public interface IUpdateApplier
{
    /// <summary>Applies a plan.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="staged">The downloaded files.</param>
    /// <param name="progress">
    /// Receives the progress of each activity: at its start, about every 100 files and at its end. The reports come
    /// one at a time and in order, from any thread. Nothing is reported for a plan without files to fetch.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    /// <remarks>
    /// Requires every ToFetch file in <paramref name="staged"/>. Refuses while the game runs from the game folder.
    /// Journal steps (JSON lines, on disk before the step): Begin(sequence) → per file Backup(path) and Place(path)
    /// → per deleted file Backup(path) → Commit → index saved → End. Old files go to state\backup\&lt;sequence&gt;\.
    /// After End, backups and staged files of this plan are deleted.
    /// </remarks>
    ValueTask ApplyAsync(UpdatePlan plan, StagedSet staged, IProgress<ApplyProgress>? progress, CancellationToken cancellationToken);

    /// <summary>Must run before anything else on start. Completes a committed apply or undoes an uncommitted one.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>What was done.</returns>
    ValueTask<JournalRecovery> RecoverAsync(CancellationToken cancellationToken);
}
