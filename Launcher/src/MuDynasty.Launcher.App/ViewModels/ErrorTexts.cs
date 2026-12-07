// <copyright file="ErrorTexts.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

using MuDynasty.Launcher.App.Resources;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>The texts of the failures.</summary>
public static class ErrorTexts
{
    /// <summary>Gets the text of an error code.</summary>
    /// <param name="code">The code.</param>
    /// <returns>The text.</returns>
    public static string For(LauncherErrorCode code) => code switch
    {
        LauncherErrorCode.NoTrustedKeys => Strings.ErrorNoTrustedKeys,
        LauncherErrorCode.ManifestUnavailable => Strings.ErrorManifestUnavailable,
        LauncherErrorCode.ManifestRejected => Strings.ErrorManifestRejected,
        LauncherErrorCode.ClockSkew => Strings.ErrorClockSkew,
        LauncherErrorCode.InsufficientDiskSpace => Strings.ErrorInsufficientDiskSpace,
        LauncherErrorCode.DownloadFailed => Strings.ErrorDownloadFailed,
        LauncherErrorCode.ApplyFailed => Strings.ErrorApplyFailed,
        LauncherErrorCode.GameRunning => Strings.ErrorGameRunning,
        LauncherErrorCode.ExecutableMismatch => Strings.ErrorExecutableMismatch,
        LauncherErrorCode.LaunchFailed => Strings.ErrorLaunchFailed,
        LauncherErrorCode.UnsafeInstallPath => Strings.ErrorUnsafeInstallPath,
        _ => Strings.ErrorUnexpected,
    };
}
