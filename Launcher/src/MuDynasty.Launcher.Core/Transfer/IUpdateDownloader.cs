// <copyright file="IUpdateDownloader.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

using MuDynasty.Launcher.Core.Planning;

/// <summary>Downloads the files of a plan.</summary>
public interface IUpdateDownloader
{
    /// <summary>Downloads and verifies the files of a plan.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="progress">Receives the progress.</param>
    /// <param name="cancellationToken">The cancellation token; cancelling pauses.</param>
    /// <returns>The staged files.</returns>
    /// <remarks>
    /// Checks free space first (packed + final + 10 %). Resumes cache\objects\&lt;packedSha256&gt;.part with Range.
    /// Verifies packedSha256, decompresses with a hard cap of File.Size, verifies sha256, writes cache\staged\&lt;sha256&gt;.
    /// Pausing is cancelling; calling again resumes. Never writes into the game folder.
    /// </remarks>
    ValueTask<StagedSet> DownloadAsync(UpdatePlan plan, IProgress<TransferProgress>? progress, CancellationToken cancellationToken);
}
