// <copyright file="ILauncherStateStore.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

/// <summary>Persists the launcher state.</summary>
public interface ILauncherStateStore
{
    /// <summary>Loads the state.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The state; the default state if it is missing.</returns>
    ValueTask<LauncherState> LoadAsync(CancellationToken cancellationToken);

    /// <summary>Saves the state.</summary>
    /// <param name="state">The state.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    ValueTask SaveAsync(LauncherState state, CancellationToken cancellationToken);
}
