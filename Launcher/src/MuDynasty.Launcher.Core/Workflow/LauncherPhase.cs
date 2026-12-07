// <copyright file="LauncherPhase.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Workflow;

/// <summary>What the launcher is doing.</summary>
public enum LauncherPhase
{
    /// <summary>Recovering the journal and loading the state.</summary>
    Starting,

    /// <summary>The game is not installed.</summary>
    NotInstalled,

    /// <summary>Asking for the current version.</summary>
    CheckingVersion,

    /// <summary>Checking the installed files.</summary>
    VerifyingFiles,

    /// <summary>Downloading.</summary>
    Downloading,

    /// <summary>The download is paused.</summary>
    Paused,

    /// <summary>Moving the downloaded files into the game folder.</summary>
    Applying,

    /// <summary>A newer version exists.</summary>
    UpdateAvailable,

    /// <summary>The game can be played.</summary>
    Ready,

    /// <summary>The game runs.</summary>
    Playing,

    /// <summary>Extra files block playing.</summary>
    BlockedByExtraFiles,

    /// <summary>A running program blocks playing.</summary>
    BlockedByProcess,

    /// <summary>The launcher must be updated first.</summary>
    LauncherOutdated,

    /// <summary>Something failed.</summary>
    Error,
}
