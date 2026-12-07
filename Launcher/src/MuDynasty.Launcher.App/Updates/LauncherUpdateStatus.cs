// <copyright file="LauncherUpdateStatus.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

/// <summary>How an attempt to update the launcher ended.</summary>
internal enum LauncherUpdateStatus
{
    /// <summary>The launcher is being replaced and starts again.</summary>
    Restarting,

    /// <summary>The manifest names nothing newer than the running launcher.</summary>
    UpToDate,

    /// <summary>The update is not the one which the signed manifest names, or fails a check.</summary>
    Rejected,

    /// <summary>This copy was not installed, so it cannot be replaced.</summary>
    NotInstalled,

    /// <summary>The manifest, the feed or the download could not be obtained.</summary>
    Failed,

    /// <summary>The package is downloaded, but this is not the moment to restart.</summary>
    Postponed,
}
