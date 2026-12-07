// <copyright file="MotionMode.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

/// <summary>What the animations do.</summary>
public enum MotionMode
{
    /// <summary>The animations run.</summary>
    Running,

    /// <summary>The window cannot be seen, so the current frame stays.</summary>
    Paused,

    /// <summary>The animations are off and everything shows its final state.</summary>
    Still,
}
