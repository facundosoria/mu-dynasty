// <copyright file="IGameProcessDetector.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Launch;

/// <summary>Finds the running game.</summary>
public interface IGameProcessDetector
{
    /// <summary>Gets the process ids whose main module lives in the game folder.</summary>
    /// <param name="gameDirectory">The game folder.</param>
    /// <returns>The process ids.</returns>
    IReadOnlyList<int> FindRunning(string gameDirectory);
}
