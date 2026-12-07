// <copyright file="IniGameConfigStore.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Launch;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>Reads and writes the <c>config.ini</c> of the game in the folder of the player.</summary>
/// <remarks>
/// <para>
/// The keys are those of <c>MuMain/src/source/Data/GameConfig</c>. The client reads the window mode from
/// <c>[Window] Mode</c> (<c>Windowed</c>, <c>Borderless</c> or <c>Fullscreen</c>) and uses the older
/// <c>[Window] Windowed</c> only when <c>Mode</c> is missing; saving, it removes <c>Windowed</c>. Both are written:
/// <c>Mode</c> decides, and a borderless player who does not choose a window keeps the borderless mode.
/// </para>
/// <para>
/// A file which does not exist yet starts as a copy of the <c>config.ini.template</c> of the game folder, as the
/// client itself would create it, so that the published defaults are not lost.
/// </para>
/// <para>
/// A file which cannot be read, or is too large to be a configuration, reads as empty, so that it never keeps the
/// player from playing; writing keeps it beside the new one as <c>config.ini.bak</c>.
/// </para>
/// </remarks>
internal sealed class IniGameConfigStore : IGameConfigStore, IDisposable
{
    /// <summary>The name of the template which the client ships next to its executable.</summary>
    public const string TemplateFileName = "config.ini.template";

    private const string ProductFolder = "MuMain";
    private const string FileName = "config.ini";
    private const string BackupSuffix = ".bak";
    private const long MaxFileBytes = 1024 * 1024;

    private const string Window = "Window";
    private const string Login = "LOGIN";
    private const string Audio = "Audio";
    private const string Connection = "CONNECTION SETTINGS";

    private const string WindowedMode = "Windowed";
    private const string BorderlessMode = "Borderless";
    private const string FullscreenMode = "Fullscreen";

    private const int MaxVolume = 10;

    // The defaults of the client (CfgDefaults).
    private static readonly GameSettings Defaults = new(1024, 768, true, "Eng", 5, 5);

    private readonly string _applicationData;
    private readonly string? _templatePath;
    private readonly SemaphoreSlim _writing = new(1, 1);

    /// <summary>Initializes a new instance of the <see cref="IniGameConfigStore"/> class.</summary>
    /// <param name="templatePath">The template of the game folder, if there is one.</param>
    /// <param name="applicationData">
    /// The application data folder of the player; the one of Windows (<c>%APPDATA%</c>) if not given.
    /// </param>
    public IniGameConfigStore(string? templatePath = null, string? applicationData = null)
    {
        this._templatePath = templatePath;
        this._applicationData = applicationData ?? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    }

    /// <inheritdoc />
    public string GetConfigPath(ClientInfo client)
    {
        ArgumentNullException.ThrowIfNull(client);
        var folder = client.UserFolderName;
        if (!ManifestPath.TryCreate(folder, out _, out _) || folder.Contains('/', StringComparison.Ordinal))
        {
            throw new ArgumentException("The user folder of the client is not a folder name.", nameof(client));
        }

        return Path.Combine(this._applicationData, ProductFolder, folder, FileName);
    }

    /// <inheritdoc />
    public async ValueTask<GameSettings> ReadAsync(ClientInfo client, CancellationToken cancellationToken)
    {
        var (document, _) = await this.LoadAsync(this.GetConfigPath(client), cancellationToken).ConfigureAwait(false);
        return new GameSettings(
            Positive(document.Get(Window, "Width"), Defaults.Width),
            Positive(document.Get(Window, "Height"), Defaults.Height),
            ReadWindowed(document),
            document.Get(Login, "Language") is { Length: > 0 } language ? language : Defaults.Language,
            Volume(document.Get(Audio, "SoundVolume"), Defaults.SoundVolume),
            Volume(document.Get(Audio, "MusicVolume"), Defaults.MusicVolume));
    }

    /// <inheritdoc />
    public async ValueTask WriteAsync(ClientInfo client, GameSettings settings, ServerEndpoint server, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(server);
        var path = this.GetConfigPath(client);

        await this._writing.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var (document, unusable) = await this.LoadAsync(path, cancellationToken).ConfigureAwait(false);
            var mode = FullscreenMode;
            if (settings.Windowed)
            {
                mode = WindowedMode;
            }
            else if (string.Equals(document.Get(Window, "Mode"), BorderlessMode, StringComparison.OrdinalIgnoreCase))
            {
                mode = BorderlessMode;
            }

            document.Set(Window, "Width", Number(settings.Width));
            document.Set(Window, "Height", Number(settings.Height));
            document.Set(Window, "Mode", mode);
            document.Set(Window, "Windowed", settings.Windowed ? "1" : "0");
            document.Set(Login, "Language", settings.Language);
            document.Set(Audio, "SoundVolume", Number(Math.Clamp(settings.SoundVolume, 0, MaxVolume)));
            document.Set(Audio, "MusicVolume", Number(Math.Clamp(settings.MusicVolume, 0, MaxVolume)));
            document.Set(Connection, "ServerIP", server.Host);
            document.Set(Connection, "ServerPort", Number(server.Port));

            await ReplaceAsync(path, document.ToBytes(), unusable, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            this._writing.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => this._writing.Dispose();

    // The new content is complete on disk before it takes the place of the old file.
    private static async Task ReplaceAsync(string path, byte[] content, bool keepOld, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await using (stream.ConfigureAwait(false))
            {
                await stream.WriteAsync(content, cancellationToken).ConfigureAwait(false);
                stream.Flush(flushToDisk: true);
            }

            if (keepOld)
            {
                File.Move(path, path + BackupSuffix, overwrite: true);
            }

            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    // Neither content nor unusable means that there is no file.
    private static async Task<(byte[]? Content, bool Unusable)> ReadFileAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            var file = new FileInfo(path);
            if (!file.Exists)
            {
                return (null, false);
            }

            return file.Length <= MaxFileBytes
                ? (await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false), false)
                : (null, true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return (null, true);
        }
    }

    private static bool ReadWindowed(IniDocument document)
    {
        var mode = document.Get(Window, "Mode");
        if (string.Equals(mode, WindowedMode, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(mode, BorderlessMode, StringComparison.OrdinalIgnoreCase)
            || string.Equals(mode, FullscreenMode, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return int.TryParse(document.Get(Window, "Windowed"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var windowed)
            ? windowed != 0
            : Defaults.Windowed;
    }

    private static int Positive(string? text, int fallback)
        => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value > 0 ? value : fallback;

    private static int Volume(string? text, int fallback)
        => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? Math.Clamp(value, 0, MaxVolume)
            : fallback;

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    // Unusable is about the file of the player, never about the template.
    private async Task<(IniDocument Document, bool Unusable)> LoadAsync(string path, CancellationToken cancellationToken)
    {
        var (content, unusable) = await ReadFileAsync(path, cancellationToken).ConfigureAwait(false);
        if (content is null && !unusable && this._templatePath is not null)
        {
            (content, _) = await ReadFileAsync(this._templatePath, cancellationToken).ConfigureAwait(false);
        }

        return (IniDocument.Parse(content ?? []), unusable);
    }
}
