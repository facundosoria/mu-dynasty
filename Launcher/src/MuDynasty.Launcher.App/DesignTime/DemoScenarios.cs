// <copyright file="DemoScenarios.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.DesignTime;

using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Scanning;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>Believable snapshots of every phase.</summary>
public static class DemoScenarios
{
    /// <summary>The client version of the demo.</summary>
    public const string ClientVersion = "1.0.3";

    /// <summary>The launcher version of the demo.</summary>
    public const string LauncherVersion = "1.0.0";

    /// <summary>The bytes of the demo download.</summary>
    public const long DownloadBytes = 705L * Mebibyte;

    /// <summary>The files of the demo download.</summary>
    public const int DownloadFiles = 1380;

    /// <summary>The speed of the demo download.</summary>
    public const double DownloadSpeed = 12.4 * Mebibyte;

    private const long Mebibyte = 1024 * 1024;

    /// <summary>Gets the extra files of the demo.</summary>
    public static IReadOnlyList<ExtraFileFinding> ExtraFiles { get; } =
    [
        new("dinput8.dll", ExtraFileAction.Block, ExtraFileReason.BlockedPattern),
        new("plugins/speed.asi", ExtraFileAction.Block, ExtraFileReason.BlockedPattern),
        new("Main.exe.local", ExtraFileAction.Block, ExtraFileReason.DllRedirection),
        new("notas.txt", ExtraFileAction.Warn, ExtraFileReason.Unknown),
    ];

    /// <summary>Gets the findings of a folder which distinguishes case: the folder and two twin files.</summary>
    public static IReadOnlyList<ExtraFileFinding> CaseSensitiveFiles { get; } =
    [
        new("Data/Local", ExtraFileAction.Block, ExtraFileReason.CaseSensitiveDirectory),
        new("Data/Local/Text.bmd", ExtraFileAction.Block, ExtraFileReason.CaseSensitiveDirectory),
        new("Data/Local/text.bmd", ExtraFileAction.Block, ExtraFileReason.CaseSensitiveDirectory),
    ];

    /// <summary>Gets the blocked programs of the demo.</summary>
    public static IReadOnlyList<BlockedProcess> BlockedProcesses { get; } =
    [
        new(
            new RunningProcessInfo(4120, "cheatengine-x86_64.exe", "Cheat Engine"),
            new ProcessRule("cheatengine*", null)),
    ];

    /// <summary>Gets the snapshot of a phase.</summary>
    /// <param name="phase">The phase.</param>
    /// <returns>The snapshot.</returns>
    public static LauncherSnapshot For(LauncherPhase phase)
    {
        var (action, enabled) = phase switch
        {
            LauncherPhase.NotInstalled => (PrimaryAction.Install, true),
            LauncherPhase.Downloading => (PrimaryAction.Pause, true),
            LauncherPhase.Paused => (PrimaryAction.Resume, true),
            LauncherPhase.UpdateAvailable => (PrimaryAction.Update, true),
            LauncherPhase.Ready => (PrimaryAction.Play, true),
            LauncherPhase.BlockedByExtraFiles or LauncherPhase.BlockedByProcess => (PrimaryAction.Review, true),
            LauncherPhase.LauncherOutdated => (PrimaryAction.UpdateLauncher, true),
            LauncherPhase.Error => (PrimaryAction.Retry, true),
            _ => (PrimaryAction.None, false),
        };
        var installed = phase is not (LauncherPhase.Starting or LauncherPhase.NotInstalled or LauncherPhase.CheckingVersion);
        var snapshot = new LauncherSnapshot(
            phase,
            action,
            enabled,
            phase is LauncherPhase.Downloading or LauncherPhase.Paused ? Transfer(0.62) : null,
            phase == LauncherPhase.VerifyingFiles ? new ScanProgress(9812, 16004, 430 * Mebibyte, 704 * Mebibyte) : null,
            new ServerStatus(ServerAvailability.Online, 132),
            phase switch
            {
                LauncherPhase.NotInstalled or LauncherPhase.Starting or LauncherPhase.CheckingVersion => null,
                LauncherPhase.UpdateAvailable => "1.0.2",
                _ => ClientVersion,
            },
            LauncherVersion,
            phase == LauncherPhase.NotInstalled ? 700 * Mebibyte : null,
            0,
            phase == LauncherPhase.BlockedByExtraFiles ? ExtraFiles : [],
            phase == LauncherPhase.BlockedByProcess ? BlockedProcesses : [],
            phase switch
            {
                LauncherPhase.LauncherOutdated => new LauncherMessage(LauncherErrorCode.None, "1.1.0", null),
                LauncherPhase.Error => new LauncherMessage(
                    LauncherErrorCode.DownloadFailed,
                    "Data/World8/mini_map.OZT",
                    "timed out after 30 s on every mirror (HTTP)"),
                _ => null,
            });
        return installed
            ? snapshot with
            {
                Client = new ClientInfo(ManifestPath.Create("Main.exe"), "MuDynasty", null),
                GameServer = new ServerEndpoint("play.example.invalid", 44405),
            }
            : snapshot;
    }

    /// <summary>Gets the download progress at a share of the whole.</summary>
    /// <param name="share">The share, 0-1.</param>
    /// <returns>The progress.</returns>
    public static TransferProgress Transfer(double share)
    {
        var done = (long)Math.Ceiling(DownloadBytes * share);
        return new TransferProgress(
            done,
            DownloadBytes,
            (int)Math.Round(DownloadFiles * share * 0.25),
            DownloadFiles,
            DownloadSpeed,
            TimeSpan.FromSeconds((DownloadBytes - done) / DownloadSpeed));
    }
}
