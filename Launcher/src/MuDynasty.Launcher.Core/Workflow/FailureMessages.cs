// <copyright file="FailureMessages.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Workflow;

using MuDynasty.Launcher.Core.Apply;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.Core.Transfer;

/// <summary>Turns a failure into the message which the window explains.</summary>
internal static class FailureMessages
{
    /// <summary>Explains a failure.</summary>
    /// <param name="stage">What the workflow was doing.</param>
    /// <param name="exception">The failure.</param>
    /// <returns>The message, whose detail holds no folder of the player.</returns>
    public static LauncherMessage For(WorkflowStage stage, Exception exception)
    {
        var (code, argument) = exception switch
        {
            UnsafePathException unsafePath => (LauncherErrorCode.UnsafeInstallPath, unsafePath.RelativePath),
            InsufficientDiskSpaceException => (LauncherErrorCode.InsufficientDiskSpace, null),
            GameRunningException => (LauncherErrorCode.GameRunning, null),
            ExecutableMismatchException mismatch => (LauncherErrorCode.ExecutableMismatch, mismatch.Path.Value),
            ManifestUnavailableException unavailable => (Classify(unavailable), null),
            ManifestRejectedException rejected => (
                rejected.Reason == ManifestRejectionReason.NotYetValid ? LauncherErrorCode.ClockSkew : LauncherErrorCode.ManifestRejected,
                null),
            ObjectUnavailableException missing => (LauncherErrorCode.DownloadFailed, missing.File.Path.Value),
            _ => (ByStage(stage), (string?)null),
        };
        return new LauncherMessage(code, argument, Redact($"{exception.GetType().Name}: {exception.Message}"));
    }

    /// <summary>Replaces the folders of the player in a text by the variables which name them.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text without the name of the player.</returns>
    public static string Redact(string text)
    {
        // The longer folders come first, because they lie inside the profile.
        (Environment.SpecialFolder Folder, string Name)[] folders =
        [
            (Environment.SpecialFolder.LocalApplicationData, "%LOCALAPPDATA%"),
            (Environment.SpecialFolder.ApplicationData, "%APPDATA%"),
            (Environment.SpecialFolder.UserProfile, "%USERPROFILE%"),
        ];
        foreach (var (folder, name) in folders)
        {
            var path = Environment.GetFolderPath(folder);
            if (path.Length > 0)
            {
                text = text.Replace(path, name, StringComparison.OrdinalIgnoreCase);
            }
        }

        return text;
    }

    private static LauncherErrorCode ByStage(WorkflowStage stage) => stage switch
    {
        WorkflowStage.Download => LauncherErrorCode.DownloadFailed,
        WorkflowStage.Recover or WorkflowStage.Apply => LauncherErrorCode.ApplyFailed,
        WorkflowStage.Launch => LauncherErrorCode.LaunchFailed,
        _ => LauncherErrorCode.Unexpected,
    };

    // A document which arrived and was refused says more than a source which did not answer.
    private static LauncherErrorCode Classify(ManifestUnavailableException exception)
    {
        var errors = exception.Attempts.Select(attempt => attempt.Error).ToList();
        if (errors.Any(error => error is ManifestRejectedException { Reason: ManifestRejectionReason.NotYetValid }
            or KeysRejectedException { Reason: KeysRejectionReason.NotYetValid }))
        {
            return LauncherErrorCode.ClockSkew;
        }

        return exception.Attempts.Any(attempt => attempt.Failure == ManifestFetchFailure.Rejected)
            ? LauncherErrorCode.ManifestRejected
            : LauncherErrorCode.ManifestUnavailable;
    }
}
