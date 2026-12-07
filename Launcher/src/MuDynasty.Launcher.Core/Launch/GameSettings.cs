// <copyright file="GameSettings.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Launch;

/// <summary>The settings of the game which the launcher edits.</summary>
/// <param name="Width">The window width.</param>
/// <param name="Height">The window height.</param>
/// <param name="Windowed">Whether the game runs in a window.</param>
/// <param name="Language">MuMain [LOGIN] Language, e.g. "Eng", "Spn".</param>
/// <param name="SoundVolume">The effects volume, 0-10.</param>
/// <param name="MusicVolume">The music volume, 0-10.</param>
public sealed record GameSettings(
    int Width,
    int Height,
    bool Windowed,
    string Language,
    int SoundVolume,
    int MusicVolume);
