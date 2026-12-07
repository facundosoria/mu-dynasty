// <copyright file="MotionPolicy.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

/// <summary>Decides what the animations do.</summary>
public static class MotionPolicy
{
    /// <summary>Decides from the settings and the visibility of the window.</summary>
    /// <param name="systemAnimations">Whether Windows allows animations.</param>
    /// <param name="playerAnimations">Whether the player allows animations.</param>
    /// <param name="minimized">Whether the window is minimized.</param>
    /// <param name="covered">Whether other windows hide the window.</param>
    /// <returns>The mode.</returns>
    public static MotionMode Decide(bool systemAnimations, bool playerAnimations, bool minimized, bool covered)
    {
        if (!systemAnimations || !playerAnimations)
        {
            return MotionMode.Still;
        }

        return minimized || covered ? MotionMode.Paused : MotionMode.Running;
    }
}
