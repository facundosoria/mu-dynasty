// <copyright file="LauncherErrorCode.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Workflow;

/// <summary>The failures which the window explains.</summary>
public enum LauncherErrorCode
{
    /// <summary>No error.</summary>
    None,

    /// <summary>The launcher was built without root keys.</summary>
    NoTrustedKeys,

    /// <summary>No manifest could be obtained.</summary>
    ManifestUnavailable,

    /// <summary>The manifest was rejected.</summary>
    ManifestRejected,

    /// <summary>The clock of the computer is wrong.</summary>
    ClockSkew,

    /// <summary>The drive is full.</summary>
    InsufficientDiskSpace,

    /// <summary>The download failed.</summary>
    DownloadFailed,

    /// <summary>The files could not be applied.</summary>
    ApplyFailed,

    /// <summary>The game is running.</summary>
    GameRunning,

    /// <summary>An executable differs from the manifest.</summary>
    ExecutableMismatch,

    /// <summary>The game could not be started.</summary>
    LaunchFailed,

    /// <summary>
    /// A path of the installation goes through a link or a cloud placeholder, such as OneDrive files on demand.
    /// The argument of the message is the path, relative to the install root.
    /// </summary>
    UnsafeInstallPath,

    /// <summary>Anything else.</summary>
    Unexpected,
}
