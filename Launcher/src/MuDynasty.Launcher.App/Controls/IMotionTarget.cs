// <copyright file="IMotionTarget.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

/// <summary>A part of the window which the motion clock animates.</summary>
public interface IMotionTarget
{
    /// <summary>Shows the frame of a moment.</summary>
    /// <param name="time">The seconds which the animations have run since the window opened.</param>
    /// <param name="elapsed">The seconds since the previous frame.</param>
    void Animate(double time, double elapsed);

    /// <summary>Shows the still state which is used when the animations are off.</summary>
    void Rest();
}
