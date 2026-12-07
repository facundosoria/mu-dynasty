// <copyright file="IUiDispatcher.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

/// <summary>Moves work to the thread of the user interface.</summary>
public interface IUiDispatcher
{
    /// <summary>Runs an action on the user interface thread, at once if the caller is already on it.</summary>
    /// <param name="action">The action.</param>
    void Post(Action action);
}
