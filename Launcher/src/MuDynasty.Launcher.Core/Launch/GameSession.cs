// <copyright file="GameSession.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Launch;

/// <summary>A started game.</summary>
/// <param name="ProcessId">The process id.</param>
/// <param name="Exited">Completes with the exit code.</param>
/// <param name="StartedAt">When the game started.</param>
public sealed record GameSession(int ProcessId, Task<int> Exited, DateTimeOffset StartedAt);
