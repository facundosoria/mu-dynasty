// <copyright file="ScanProgress.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Scanning;

/// <summary>The progress of a scan.</summary>
/// <param name="FilesDone">The checked files.</param>
/// <param name="FilesTotal">All files.</param>
/// <param name="BytesHashed">The hashed bytes.</param>
/// <param name="BytesToHash">All bytes to hash.</param>
public sealed record ScanProgress(int FilesDone, int FilesTotal, long BytesHashed, long BytesToHash);
