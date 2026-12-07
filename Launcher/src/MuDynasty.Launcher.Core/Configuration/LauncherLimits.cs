// <copyright file="LauncherLimits.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Configuration;

/// <summary>The size limits of everything which is read from the network.</summary>
/// <param name="MaxEnvelopeBytes">The largest manifest envelope.</param>
/// <param name="MaxPayloadBytes">The largest manifest payload.</param>
/// <param name="MaxFileBytes">The largest file of a manifest.</param>
/// <param name="MaxFiles">The most files of a manifest.</param>
/// <param name="MaxKeysBytes">The largest keys envelope.</param>
/// <param name="MaxStatusBytes">The largest server status response.</param>
public sealed record LauncherLimits(
    long MaxEnvelopeBytes = 16 * 1024 * 1024,
    long MaxPayloadBytes = 32 * 1024 * 1024,
    long MaxFileBytes = 512L * 1024 * 1024,
    int MaxFiles = 30_000,
    long MaxKeysBytes = 64 * 1024,
    long MaxStatusBytes = 64 * 1024);
