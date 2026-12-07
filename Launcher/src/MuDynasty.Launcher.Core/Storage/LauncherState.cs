// <copyright file="LauncherState.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

/// <summary>What the launcher remembers between runs.</summary>
/// <remarks>
/// <see cref="LastKeysVersion"/> was added to the contract of the architecture document, which asks the manifest
/// provider to remember it. The cached keys document itself is the file <see cref="InstallLayout.KeysCachePath"/>.
/// </remarks>
/// <param name="LastSequence">The highest manifest sequence which was accepted.</param>
/// <param name="LastFullCheck">When the last full scan finished.</param>
/// <param name="FullCheckRequested">Set after a crash of the game or a failed apply.</param>
/// <param name="LastKeysVersion">The highest keys document version which was accepted.</param>
public sealed record LauncherState(
    long LastSequence,
    DateTimeOffset? LastFullCheck,
    bool FullCheckRequested,
    long LastKeysVersion);
