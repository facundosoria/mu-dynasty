// <copyright file="FakeLauncherSettingsStore.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.DesignTime;

using System.IO;
using MuDynasty.Launcher.App.ViewModels;

/// <summary>Keeps the settings of the launcher in memory.</summary>
public sealed class FakeLauncherSettingsStore : ILauncherSettingsStore
{
    private LauncherSettings _settings;

    /// <summary>Initializes a new instance of the <see cref="FakeLauncherSettingsStore"/> class.</summary>
    /// <param name="animations">Whether the animations start switched on.</param>
    public FakeLauncherSettingsStore(bool animations = true) => this._settings = new LauncherSettings(null, animations);

    /// <inheritdoc />
    public string InstallFolder => @"%LOCALAPPDATA%\MU Dynasty";

    /// <inheritdoc />
    public string LogsFolder { get; } = Path.Combine(Path.GetTempPath(), "MuDynastyLauncherDemo", "logs");

    /// <inheritdoc />
    public LauncherSettings Read() => this._settings;

    /// <inheritdoc />
    public void Write(LauncherSettings settings) => this._settings = settings;
}
