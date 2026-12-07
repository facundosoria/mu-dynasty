// <copyright file="LauncherSnapshot.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Workflow;

using MuDynasty.Launcher.Core.Apply;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Scanning;
using MuDynasty.Launcher.Core.Transfer;

/// <summary>Everything the window shows.</summary>
/// <param name="Phase">What the launcher is doing.</param>
/// <param name="Action">What the main button does.</param>
/// <param name="ActionEnabled">Whether the main button can be used.</param>
/// <param name="Transfer">The download progress.</param>
/// <param name="Scan">The scan progress.</param>
/// <param name="Server">The state of the server.</param>
/// <param name="ClientVersion">The client version, if known.</param>
/// <param name="LauncherVersion">The launcher version.</param>
/// <param name="InstallSizeBytes">The size shown by the install button.</param>
/// <param name="RepairedFiles">The number of repaired files; 0 means there is nothing to say.</param>
/// <param name="ExtraFiles">The Block and Warn findings to show in the review.</param>
/// <param name="BlockedProcesses">The blocked processes.</param>
/// <param name="Message">The current message.</param>
public sealed record LauncherSnapshot(
    LauncherPhase Phase,
    PrimaryAction Action,
    bool ActionEnabled,
    TransferProgress? Transfer,
    ScanProgress? Scan,
    ServerStatus Server,
    string? ClientVersion,
    string LauncherVersion,
    long? InstallSizeBytes,
    int RepairedFiles,
    IReadOnlyList<ExtraFileFinding> ExtraFiles,
    IReadOnlyList<BlockedProcess> BlockedProcesses,
    LauncherMessage? Message)
{
    /// <summary>Gets the client section of the current manifest; <see langword="null"/> until a manifest is verified.</summary>
    public ClientInfo? Client { get; init; }

    /// <summary>Gets the game server of the current manifest; <see langword="null"/> until a manifest is verified.</summary>
    public ServerEndpoint? GameServer { get; init; }

    /// <summary>Gets the progress of the apply while the phase is <see cref="LauncherPhase.Applying"/>, once known.</summary>
    public ApplyProgress? Apply { get; init; }
}
