// <copyright file="ServerStatus.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Launch;

/// <summary>The state of the game server.</summary>
/// <param name="Availability">Whether it can be played.</param>
/// <param name="PlayersOnline">The number of players, if known.</param>
public sealed record ServerStatus(ServerAvailability Availability, int? PlayersOnline);
