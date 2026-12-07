// <copyright file="LauncherSettings.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

/// <summary>The settings of the launcher itself.</summary>
/// <param name="MaxBytesPerSecond">The download speed limit; <see langword="null"/> means no limit.</param>
/// <param name="AnimationsEnabled">Whether the player wants the animations of the window.</param>
public sealed record LauncherSettings(long? MaxBytesPerSecond, bool AnimationsEnabled);
