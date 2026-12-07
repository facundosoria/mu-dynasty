// <copyright file="JsonLauncherStateStore.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

using System.Text.Json;
using Microsoft.Extensions.Logging;

/// <summary>Keeps the launcher state in <see cref="InstallLayout.StatePath"/>.</summary>
internal sealed partial class JsonLauncherStateStore : ILauncherStateStore
{
    private static readonly LauncherState Default = new(0, null, false, 0);

    private readonly InstallLayout _layout;
    private readonly ILogger<JsonLauncherStateStore> _logger;

    /// <summary>Initializes a new instance of the <see cref="JsonLauncherStateStore"/> class.</summary>
    /// <param name="layout">The installation folders.</param>
    /// <param name="logger">The logger.</param>
    public JsonLauncherStateStore(InstallLayout layout, ILogger<JsonLauncherStateStore> logger)
    {
        this._layout = layout;
        this._logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask<LauncherState> LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var path = SafePath.Ensure(this._layout.Root, this._layout.StatePath);
            if (!File.Exists(path))
            {
                return Default;
            }

            var bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
            var state = JsonSerializer.Deserialize(bytes, StorageJsonContext.Default.LauncherState);
            if (state is { LastSequence: >= 0, LastKeysVersion: >= 0 })
            {
                return state;
            }

            this.LogUnreadable("InvalidValue");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            this.LogUnreadable(exception.GetType().Name);
        }

        // Something which was remembered is lost, so the installed files are checked completely.
        return Default with { FullCheckRequested = true };
    }

    /// <inheritdoc />
    public ValueTask SaveAsync(LauncherState state, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(state);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(state, StorageJsonContext.Default.LauncherState);
        return AtomicFile.WriteAsync(this._layout.Root, this._layout.StatePath, bytes, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The launcher state is unreadable ({Error}); the default state is used.")]
    private partial void LogUnreadable(string error);
}
