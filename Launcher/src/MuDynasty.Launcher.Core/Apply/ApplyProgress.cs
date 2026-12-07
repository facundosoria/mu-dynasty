// <copyright file="ApplyProgress.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Apply;

/// <summary>What an apply is doing.</summary>
public enum ApplyActivity
{
    /// <summary>The downloaded files are hashed again before the first one moves.</summary>
    Verifying,

    /// <summary>The files move into the game folder.</summary>
    Installing,
}

/// <summary>The progress of an apply.</summary>
/// <param name="Activity">What the apply is doing. Each activity counts from zero.</param>
/// <param name="FilesDone">The finished files of the activity.</param>
/// <param name="FilesTotal">The files which the plan fetches.</param>
public sealed record ApplyProgress(ApplyActivity Activity, int FilesDone, int FilesTotal);
