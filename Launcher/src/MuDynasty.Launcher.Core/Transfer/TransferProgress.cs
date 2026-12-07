// <copyright file="TransferProgress.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

/// <summary>The progress of a download.</summary>
/// <param name="BytesDone">The downloaded bytes.</param>
/// <param name="BytesTotal">All bytes.</param>
/// <param name="FilesDone">The finished files.</param>
/// <param name="FilesTotal">All files.</param>
/// <param name="BytesPerSecond">The moving average over the last 5 seconds.</param>
/// <param name="Remaining">The estimated remaining time, if known.</param>
public sealed record TransferProgress(
    long BytesDone,
    long BytesTotal,
    int FilesDone,
    int FilesTotal,
    double BytesPerSecond,
    TimeSpan? Remaining);
