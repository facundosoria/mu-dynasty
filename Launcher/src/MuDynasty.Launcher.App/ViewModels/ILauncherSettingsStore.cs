// <copyright file="ILauncherSettingsStore.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

/// <summary>Reads and writes the settings of the launcher.</summary>
public interface ILauncherSettingsStore
{
    /// <summary>Gets the install folder, in the form shown to the player.</summary>
    string InstallFolder { get; }

    /// <summary>Gets the full path of the folder of the log files.</summary>
    string LogsFolder { get; }

    /// <summary>Reads the settings.</summary>
    /// <returns>The settings.</returns>
    LauncherSettings Read();

    /// <summary>Writes the settings.</summary>
    /// <param name="settings">The settings.</param>
    void Write(LauncherSettings settings);
}
