// <copyright file="SettingsViewModel.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

using System.Diagnostics.CodeAnalysis;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuDynasty.Launcher.App.Resources;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>The settings of the game and of the launcher.</summary>
public sealed class SettingsViewModel : ObservableObject
{
    private const long Mebibyte = 1024 * 1024;
    private const int PercentPerVolumeStep = 10;
    private static readonly (int Width, int Height)[] StandardResolutions = [(1280, 720), (1600, 900), (1920, 1080), (2560, 1440)];
    private static readonly int[] SpeedLimitsInMebibytes = [10, 5, 2, 1];

    private readonly ILauncherWorkflow _workflow;
    private readonly IGameConfigStore _configStore;
    private readonly ILauncherSettingsStore _settingsStore;
    private ClientInfo? _client;
    private ServerEndpoint? _server;
    private IReadOnlyList<Choice<(int Width, int Height)>> _resolutions;
    private Choice<(int Width, int Height)> _resolution;
    private Choice<string> _language;
    private Choice<long?> _speedLimit;
    private bool _windowed = true;
    private double _soundVolume;
    private double _musicVolume;
    private bool _animationsEnabled = true;
    private bool _gameAvailable;
    private string? _error;

    /// <summary>Initializes a new instance of the <see cref="SettingsViewModel"/> class.</summary>
    /// <param name="workflow">The engine.</param>
    /// <param name="configStore">The configuration of the game.</param>
    /// <param name="settingsStore">The settings of the launcher.</param>
    public SettingsViewModel(ILauncherWorkflow workflow, IGameConfigStore configStore, ILauncherSettingsStore settingsStore)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        ArgumentNullException.ThrowIfNull(configStore);
        ArgumentNullException.ThrowIfNull(settingsStore);
        this._workflow = workflow;
        this._configStore = configStore;
        this._settingsStore = settingsStore;

        this._resolutions = StandardResolutions.Select(ResolutionChoice).ToList();
        this._resolution = this._resolutions[0];
        this.Languages =
        [
            new(Strings.LanguageSpanish, "Spn"),
            new(Strings.LanguageEnglish, "Eng"),
            new(Strings.LanguagePortuguese, "Por"),
        ];
        this._language = this.Languages[0];
        this.SpeedLimits =
        [
            new(Strings.SettingsNoLimit, null),
            .. SpeedLimitsInMebibytes.Select(limit => new Choice<long?>(
                SpanishFormat.Fill(Strings.SpeedLimit, SpanishFormat.Count(limit)),
                limit * Mebibyte)),
        ];
        this._speedLimit = this.SpeedLimits[0];
        this.SaveCommand = new AsyncRelayCommand(this.SaveAsync);
    }

    /// <summary>Raised after the settings were saved.</summary>
    public event EventHandler? Saved;

    /// <summary>Gets the resolutions.</summary>
    public IReadOnlyList<Choice<(int Width, int Height)>> Resolutions
    {
        get => this._resolutions;
        private set => this.SetProperty(ref this._resolutions, value);
    }

    /// <summary>Gets the languages of the game.</summary>
    public IReadOnlyList<Choice<string>> Languages { get; private set; }

    /// <summary>Gets the speed limits.</summary>
    public IReadOnlyList<Choice<long?>> SpeedLimits { get; private set; }

    /// <summary>Gets or sets the resolution.</summary>
    public Choice<(int Width, int Height)> Resolution
    {
        get => this._resolution;
        set => this.SetProperty(ref this._resolution, value);
    }

    /// <summary>Gets or sets the language.</summary>
    public Choice<string> Language
    {
        get => this._language;
        set => this.SetProperty(ref this._language, value);
    }

    /// <summary>Gets or sets the speed limit.</summary>
    public Choice<long?> SpeedLimit
    {
        get => this._speedLimit;
        set => this.SetProperty(ref this._speedLimit, value);
    }

    /// <summary>Gets or sets a value indicating whether the game runs in a window.</summary>
    public bool Windowed
    {
        get
        {
            return this._windowed;
        }

        set
        {
            if (this.SetProperty(ref this._windowed, value))
            {
                this.OnPropertyChanged(nameof(this.FullScreen));
            }
        }
    }

    /// <summary>Gets or sets a value indicating whether the game fills the screen.</summary>
    public bool FullScreen
    {
        get => !this.Windowed;
        set => this.Windowed = !value;
    }

    /// <summary>Gets or sets the effects volume, 0-10.</summary>
    public double SoundVolume
    {
        get
        {
            return this._soundVolume;
        }

        set
        {
            if (this.SetProperty(ref this._soundVolume, value))
            {
                this.OnPropertyChanged(nameof(this.SoundText));
            }
        }
    }

    /// <summary>Gets or sets the music volume, 0-10.</summary>
    public double MusicVolume
    {
        get
        {
            return this._musicVolume;
        }

        set
        {
            if (this.SetProperty(ref this._musicVolume, value))
            {
                this.OnPropertyChanged(nameof(this.MusicText));
            }
        }
    }

    /// <summary>Gets the effects volume as a percentage.</summary>
    public string SoundText => VolumeText(this.SoundVolume);

    /// <summary>Gets the music volume as a percentage.</summary>
    public string MusicText => VolumeText(this.MusicVolume);

    /// <summary>Gets or sets a value indicating whether the window is animated.</summary>
    public bool AnimationsEnabled
    {
        get => this._animationsEnabled;
        set => this.SetProperty(ref this._animationsEnabled, value);
    }

    /// <summary>Gets a value indicating whether the settings of the game can be edited.</summary>
    public bool GameAvailable
    {
        get
        {
            return this._gameAvailable;
        }

        private set
        {
            if (this.SetProperty(ref this._gameAvailable, value))
            {
                this.OnPropertyChanged(nameof(this.Hint));
            }
        }
    }

    /// <summary>Gets the hint at the bottom of the panel.</summary>
    public string Hint => this.GameAvailable ? Strings.SettingsHint : Strings.SettingsGameUnavailable;

    /// <summary>Gets the last failure, if any.</summary>
    public string? Error
    {
        get => this._error;
        private set => this.SetProperty(ref this._error, value);
    }

    /// <summary>Gets the install folder.</summary>
    public string InstallFolder => this._settingsStore.InstallFolder;

    /// <summary>Gets the folder of the log files.</summary>
    public string LogsFolder => this._settingsStore.LogsFolder;

    /// <summary>Gets the command which saves the settings.</summary>
    public IAsyncRelayCommand SaveCommand { get; }

    /// <summary>
    /// Reads the current settings. A game configuration which cannot be read leaves the default values, says so
    /// and keeps the game settings disabled, so that saving never overwrites the file.
    /// </summary>
    /// <returns>The task.</returns>
    [SuppressMessage("Design", "CA1031", Justification = "A broken config.ini must show a message, not hide the panel.")]
    public async Task LoadAsync()
    {
        var launcher = this._settingsStore.Read();
        this.AnimationsEnabled = launcher.AnimationsEnabled;
        this.SpeedLimit = this.SpeedLimits.FirstOrDefault(choice => choice.Value == launcher.MaxBytesPerSecond) ?? this.SpeedLimits[0];

        var snapshot = this._workflow.Current;
        this._client = snapshot.Client;
        this._server = snapshot.GameServer;
        if (this._client is null || this._server is null)
        {
            return;
        }

        try
        {
            var game = await this._configStore.ReadAsync(this._client, CancellationToken.None).ConfigureAwait(true);
            this.Apply(game);
            this.GameAvailable = true;
        }
        catch (Exception)
        {
            this.Error = Strings.SettingsReadFailed;
        }
    }

    private static Choice<(int Width, int Height)> ResolutionChoice((int Width, int Height) size) =>
        new(SpanishFormat.Fill(Strings.Resolution, size.Width, size.Height), size);

    private static string VolumeText(double volume) =>
        SpanishFormat.Fill(Strings.Percent, SpanishFormat.Count((long)Math.Round(volume) * PercentPerVolumeStep));

    private void Apply(GameSettings game)
    {
        var size = (game.Width, game.Height);
        var match = this.Resolutions.FirstOrDefault(choice => choice.Value == size);
        if (match is null)
        {
            match = ResolutionChoice(size);
            this.Resolutions = [.. this.Resolutions, match];
        }

        this.Resolution = match;
        this.Windowed = game.Windowed;
        var language = this.Languages.FirstOrDefault(choice => string.Equals(choice.Value, game.Language, StringComparison.OrdinalIgnoreCase));
        if (language is null)
        {
            // A language which the launcher does not list is kept as it is.
            language = new Choice<string>(game.Language, game.Language);
            this.Languages = [.. this.Languages, language];
            this.OnPropertyChanged(nameof(this.Languages));
        }

        this.Language = language;
        this.SoundVolume = game.SoundVolume;
        this.MusicVolume = game.MusicVolume;
    }

    private async Task SaveAsync()
    {
        this.Error = null;
        try
        {
            this._settingsStore.Write(new LauncherSettings(this.SpeedLimit.Value, this.AnimationsEnabled));
            this._workflow.SetBandwidthLimit(this.SpeedLimit.Value);
            if (this.GameAvailable && this._client is not null && this._server is not null)
            {
                var game = new GameSettings(
                    this.Resolution.Value.Width,
                    this.Resolution.Value.Height,
                    this.Windowed,
                    this.Language.Value,
                    (int)Math.Round(this.SoundVolume),
                    (int)Math.Round(this.MusicVolume));
                await this._configStore.WriteAsync(this._client, game, this._server, CancellationToken.None).ConfigureAwait(true);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            this.Error = Strings.SettingsSaveFailed;
            return;
        }

        this.Saved?.Invoke(this, EventArgs.Empty);
    }
}
