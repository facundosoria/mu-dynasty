// <copyright file="MainStateFactory.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

using MuDynasty.Launcher.App.Resources;
using MuDynasty.Launcher.Core.Apply;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>Turns a snapshot into the texts of the main window (architecture §3.8, plan §7.2).</summary>
public static class MainStateFactory
{
    private const string Separator = " · ";

    /// <summary>Creates the state of a snapshot.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <returns>The state.</returns>
    public static MainState Create(LauncherSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var phase = snapshot.Phase;
        var players = PlayersText(snapshot.Server);
        var state = new MainState
        {
            ButtonText = ButtonText(snapshot),
            ButtonEnabled = snapshot.ActionEnabled && snapshot.Action != PrimaryAction.None,
            ButtonLong = snapshot.Action == PrimaryAction.UpdateLauncher,
            ButtonSubText = snapshot.Action == PrimaryAction.Install && snapshot.InstallSizeBytes is { } size
                ? SpanishFormat.Size(size)
                : null,
            Server = snapshot.Server.Availability,
            ServerText = ServerText(snapshot.Server.Availability),
            PlayersText = players is null ? null : Separator + players,
            VersionsText = VersionsText(snapshot),
            RepairEnabled = phase is not (LauncherPhase.Starting or LauncherPhase.CheckingVersion or LauncherPhase.VerifyingFiles
                or LauncherPhase.Downloading or LauncherPhase.Applying or LauncherPhase.Playing or LauncherPhase.LauncherOutdated),
        };

        return phase switch
        {
            LauncherPhase.Starting => Indeterminate(state, Strings.TextStarting),
            LauncherPhase.NotInstalled => state with { ProgressText = Strings.TextNotInstalled },
            LauncherPhase.CheckingVersion => Indeterminate(state, Strings.TextChecking),
            LauncherPhase.VerifyingFiles => Verifying(state, snapshot),
            LauncherPhase.Downloading => Transferring(state, snapshot, paused: false),
            LauncherPhase.Paused => Transferring(state, snapshot, paused: true),
            LauncherPhase.Applying => Applying(state, snapshot),
            LauncherPhase.UpdateAvailable => state with { ProgressText = UpdateText(snapshot.ClientVersion, snapshot.Message?.Argument) },
            LauncherPhase.Ready => Ready(state, snapshot),
            LauncherPhase.Playing => state with { ProgressText = Strings.TextPlaying },
            LauncherPhase.BlockedByExtraFiles => state with { Message = ExtraFilesText(snapshot.ExtraFiles) },
            LauncherPhase.BlockedByProcess => state with { Message = ProcessText(snapshot.BlockedProcesses) },
            LauncherPhase.LauncherOutdated => state with
            {
                ProgressText = string.IsNullOrEmpty(snapshot.Message?.Argument)
                    ? Strings.TextLauncherOutdated
                    : SpanishFormat.Fill(Strings.TextLauncherOutdatedVersion, snapshot.Message.Argument),
            },
            _ => state with
            {
                Message = ErrorTexts.For(snapshot.Message?.Code ?? LauncherErrorCode.Unexpected),
                HasDetails = true,
            },
        };
    }

    private static string ButtonText(LauncherSnapshot snapshot) => snapshot.Action switch
    {
        PrimaryAction.Install => Strings.ButtonInstall,
        PrimaryAction.Pause => Strings.ButtonPause,
        PrimaryAction.Resume => Strings.ButtonResume,
        PrimaryAction.Update => Strings.ButtonUpdate,
        PrimaryAction.Play => Strings.ButtonPlay,
        PrimaryAction.Review => Strings.ButtonReview,
        PrimaryAction.UpdateLauncher => Strings.ButtonUpdateLauncher,
        PrimaryAction.Retry => Strings.ButtonRetry,
        _ => snapshot.Phase switch
        {
            LauncherPhase.Starting => Strings.ButtonStarting,
            LauncherPhase.VerifyingFiles => Strings.ButtonVerifying,
            LauncherPhase.Applying => Strings.ButtonApplying,
            LauncherPhase.Playing => Strings.ButtonPlaying,
            LauncherPhase.Error => Strings.ButtonRetry,
            _ => Strings.ButtonChecking,
        },
    };

    private static MainState Indeterminate(MainState state, string text) =>
        state with { Bar = BarKind.Indeterminate, ProgressText = text };

    private static MainState Verifying(MainState state, LauncherSnapshot snapshot)
    {
        if (snapshot.Scan is not { FilesTotal: > 0 } scan)
        {
            return Indeterminate(state, Strings.TextVerifyingUnknown);
        }

        var value = Fraction(scan.FilesDone, scan.FilesTotal);
        return state with
        {
            Bar = BarKind.Progress,
            BarValue = value,
            ProgressText = SpanishFormat.Fill(Strings.TextVerifying, SpanishFormat.Count(scan.FilesDone), SpanishFormat.Count(scan.FilesTotal)),
            PercentText = Percent(value),
        };
    }

    private static MainState Transferring(MainState state, LauncherSnapshot snapshot, bool paused)
    {
        var downloading = snapshot.ClientVersion is { } version
            ? SpanishFormat.Fill(Strings.TextDownloadingVersion, version)
            : Strings.TextDownloading;
        var heading = paused ? Strings.TextPaused : downloading;
        if (snapshot.Transfer is not { } transfer)
        {
            return state with { Bar = paused ? BarKind.Paused : BarKind.Indeterminate, ProgressText = heading };
        }

        var parts = new List<string>
        {
            heading,
            SpanishFormat.Fill(Strings.TextFiles, SpanishFormat.Count(transfer.FilesDone), SpanishFormat.Count(transfer.FilesTotal)),
        };
        if (paused)
        {
            parts.Add(SpanishFormat.Fill(Strings.TextRemaining, SpanishFormat.Size(transfer.BytesTotal - transfer.BytesDone)));
        }
        else
        {
            parts.Add(SpanishFormat.Speed(transfer.BytesPerSecond));
            if (transfer.Remaining is { } remaining)
            {
                parts.Add(SpanishFormat.Duration(remaining));
            }
        }

        var value = Fraction(transfer.BytesDone, transfer.BytesTotal);
        return state with
        {
            Bar = paused ? BarKind.Paused : BarKind.Progress,
            BarValue = value,
            ProgressText = string.Join(Separator, parts),
            PercentText = Percent(value),
        };
    }

    private static MainState Applying(MainState state, LauncherSnapshot snapshot)
    {
        if (snapshot.Apply is not { FilesTotal: > 0 } apply)
        {
            return Indeterminate(state, Strings.TextApplying);
        }

        var format = apply.Activity == ApplyActivity.Verifying ? Strings.TextApplyingVerify : Strings.TextApplyingFiles;
        var value = Fraction(apply.FilesDone, apply.FilesTotal);
        return state with
        {
            Bar = BarKind.Progress,
            BarValue = value,
            ProgressText = SpanishFormat.Fill(format, SpanishFormat.Count(apply.FilesDone), SpanishFormat.Count(apply.FilesTotal)),
            PercentText = Percent(value),
        };
    }

    private static MainState Ready(MainState state, LauncherSnapshot snapshot)
    {
        if (snapshot.Server.Availability is ServerAvailability.Maintenance or ServerAvailability.Offline)
        {
            return state with
            {
                Message = snapshot.Server.Availability == ServerAvailability.Maintenance
                    ? Strings.MessageMaintenance
                    : Strings.MessageOffline,
            };
        }

        var text = snapshot.RepairedFiles switch
        {
            <= 0 => Strings.TextReady,
            1 => Strings.TextRepairedOne,
            var count => SpanishFormat.Fill(Strings.TextRepairedMany, SpanishFormat.Count(count)),
        };
        if (snapshot.ClientVersion is { } version)
        {
            text += Separator + SpanishFormat.Fill(Strings.TextVersion, version);
        }

        return state with { Bar = BarKind.Full, BarValue = 1, ProgressText = text, PercentText = Percent(1) };
    }

    // With files to fetch although the published version is the installed one, the installation needs a repair.
    private static string UpdateText(string? installed, string? published)
    {
        if (installed is null)
        {
            return Strings.TextUpdateAvailable;
        }

        return string.Equals(installed, published, StringComparison.Ordinal)
            ? Strings.TextRepairNeeded + Separator + SpanishFormat.Fill(Strings.TextVersion, installed)
            : Strings.TextUpdateAvailable + Separator + SpanishFormat.Fill(Strings.TextYouHave, installed);
    }

    private static string ExtraFilesText(IReadOnlyList<ExtraFileFinding> findings)
    {
        var count = findings.Count(finding => finding.Action is ExtraFileAction.Block or ExtraFileAction.Quarantine);
        return count == 1
            ? Strings.MessageExtraFilesOne
            : SpanishFormat.Fill(Strings.MessageExtraFilesMany, SpanishFormat.Count(count));
    }

    private static string ProcessText(IReadOnlyList<BlockedProcess> processes)
    {
        var names = processes.Select(blocked => DisplayText.Clean(blocked.Process.ImageName)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return names.Count == 0
            ? Strings.MessageProcessUnknown
            : SpanishFormat.Fill(Strings.MessageProcess, string.Join(", ", names));
    }

    private static string ServerText(ServerAvailability availability) => availability switch
    {
        ServerAvailability.Online => Strings.ServerOnline,
        ServerAvailability.Offline => Strings.ServerOffline,
        ServerAvailability.Maintenance => Strings.ServerMaintenance,
        _ => Strings.ServerUnknown,
    };

    private static string? PlayersText(ServerStatus server) => server switch
    {
        { Availability: ServerAvailability.Online, PlayersOnline: 1 } => Strings.ServerPlayersOne,
        { Availability: ServerAvailability.Online, PlayersOnline: { } count } =>
            SpanishFormat.Fill(Strings.ServerPlayersMany, SpanishFormat.Count(count)),
        _ => null,
    };

    private static string VersionsText(LauncherSnapshot snapshot)
    {
        var client = snapshot.Phase == LauncherPhase.NotInstalled
            ? Strings.ClientNotInstalled
            : snapshot.ClientVersion ?? Strings.ClientUnknown;
        return SpanishFormat.Fill(Strings.Versions, client, snapshot.LauncherVersion);
    }

    private static double Fraction(long done, long total) => total <= 0 ? 0 : Math.Clamp((double)done / total, 0, 1);

    private static string Percent(double fraction) =>
        SpanishFormat.Fill(Strings.Percent, SpanishFormat.Count((long)Math.Floor(fraction * 100)));
}
