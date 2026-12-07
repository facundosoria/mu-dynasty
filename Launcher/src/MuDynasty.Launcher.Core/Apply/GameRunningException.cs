// <copyright file="GameRunningException.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Apply;

/// <summary>The game runs from the game folder, so its files cannot be changed.</summary>
public sealed class GameRunningException : InvalidOperationException
{
    /// <summary>Initializes a new instance of the <see cref="GameRunningException"/> class.</summary>
    /// <param name="processId">The id of the game process.</param>
    public GameRunningException(int processId)
        : base($"The game is running (process {processId}).")
    {
        this.ProcessId = processId;
    }

    /// <summary>Gets the id of the game process.</summary>
    public int ProcessId { get; }
}
