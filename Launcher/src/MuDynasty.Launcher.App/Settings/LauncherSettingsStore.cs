// <copyright file="LauncherSettingsStore.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Settings;

using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using MuDynasty.Launcher.App.ViewModels;
using MuDynasty.Launcher.Core.Manifest;

/// <summary>
/// Keeps the settings of the launcher in <c>launcher.json</c>. The file stays in the default folder, also when it
/// names another folder for the installation. It holds no address and no key: those are part of the program.
/// </summary>
public sealed class LauncherSettingsStore : ILauncherSettingsStore
{
    /// <summary>The name of the file.</summary>
    public const string FileName = "launcher.json";

    private const long MaxFileBytes = 64 * 1024;
    private const string LogsFolderName = "logs";

    private const string InstallFolderProperty = "installFolder";
    private const string ChannelProperty = "channel";
    private const string SpeedProperty = "maxBytesPerSecond";
    private const string AnimationsProperty = "animationsEnabled";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    private readonly string _path;

    /// <summary>Initializes a new instance of the <see cref="LauncherSettingsStore"/> class.</summary>
    /// <param name="defaultRoot">The default folder of the installation, which also holds the file.</param>
    public LauncherSettingsStore(string defaultRoot)
    {
        ArgumentException.ThrowIfNullOrEmpty(defaultRoot);
        this._path = Path.Combine(defaultRoot, FileName);

        // The folder and the channel are read once: they cannot change while the launcher runs.
        var document = this.Load(out var problem);
        this.LoadProblem = problem;
        var folder = Text(document, InstallFolderProperty);
        this.InstallRoot = folder is not null && Path.IsPathFullyQualified(folder) ? folder : defaultRoot;
        this.Channel = Text(document, ChannelProperty) == "test" ? ManifestChannel.Test : ManifestChannel.Stable;
    }

    /// <summary>Gets the full path of the folder of the installation.</summary>
    public string InstallRoot { get; }

    /// <summary>Gets the channel of the manifests.</summary>
    public ManifestChannel Channel { get; }

    /// <summary>
    /// Gets why <c>launcher.json</c> was there at the start but could not be read, so that the defaults apply, or
    /// <see langword="null"/> when it was read or there is none.
    /// </summary>
    public string? LoadProblem { get; }

    /// <inheritdoc />
    public string InstallFolder => PlayerPaths.Shorten(this.InstallRoot);

    /// <inheritdoc />
    public string LogsFolder => Path.Combine(this.InstallRoot, LogsFolderName);

    /// <inheritdoc />
    public LauncherSettings Read()
    {
        var document = this.Load(out _);
        long? speed = document[SpeedProperty] is JsonValue number && number.TryGetValue<long>(out var limit) && limit > 0
            ? limit
            : null;
        var animations = document[AnimationsProperty] is not JsonValue flag || !flag.TryGetValue<bool>(out var enabled) || enabled;
        return new LauncherSettings(speed, animations);
    }

    /// <inheritdoc />
    public void Write(LauncherSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        // What this version does not know stays in the file.
        var document = this.Load(out _);
        document[SpeedProperty] = settings.MaxBytesPerSecond;
        document[AnimationsProperty] = settings.AnimationsEnabled;

        Directory.CreateDirectory(Path.GetDirectoryName(this._path)!);
        var temporary = this._path + ".tmp";
        File.WriteAllText(temporary, document.ToJsonString(Indented));
        File.Move(temporary, this._path, overwrite: true);
    }

    private static string? Text(JsonObject document, string name)
        => document[name] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    // The byte order mark decides the encoding: Windows PowerShell and older editors write one. Without a mark
    // the file is UTF-8, and bytes which are not are refused instead of turning into another folder name.
    private static string ReadText(string path)
    {
        using var reader = new StreamReader(
            path, new UTF8Encoding(false, throwOnInvalidBytes: true), detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    // A missing or damaged file stands for the default settings; a damaged one also gives the reason.
    private JsonObject Load(out string? problem)
    {
        problem = null;
        try
        {
            var file = new FileInfo(this._path);
            if (!file.Exists)
            {
                return [];
            }

            if (file.Length > MaxFileBytes)
            {
                problem = $"It is larger than {MaxFileBytes} bytes.";
                return [];
            }

            if (JsonNode.Parse(ReadText(this._path)) is not JsonObject document)
            {
                problem = "It does not hold a JSON object.";
                return [];
            }

            // The properties are read on first use; asking for them finds names which appear twice.
            _ = document.Count;
            return document;
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or IOException or UnauthorizedAccessException)
        {
            problem = exception.Message;
            return [];
        }
    }
}
