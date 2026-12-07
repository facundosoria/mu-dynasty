// <copyright file="JsonLocalIndexStore.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

using System.Text.Json;
using Microsoft.Extensions.Logging;

/// <summary>Keeps the local index in <see cref="InstallLayout.IndexPath"/>.</summary>
internal sealed partial class JsonLocalIndexStore : ILocalIndexStore
{
    private readonly InstallLayout _layout;
    private readonly ILogger<JsonLocalIndexStore> _logger;

    /// <summary>Initializes a new instance of the <see cref="JsonLocalIndexStore"/> class.</summary>
    /// <param name="layout">The installation folders.</param>
    /// <param name="logger">The logger.</param>
    public JsonLocalIndexStore(InstallLayout layout, ILogger<JsonLocalIndexStore> logger)
    {
        this._layout = layout;
        this._logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask<LocalIndex?> LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var path = SafePath.Ensure(this._layout.Root, this._layout.IndexPath);
            if (!File.Exists(path))
            {
                return null;
            }

            var bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
            var document = JsonSerializer.Deserialize(bytes, StorageJsonContext.Default.LocalIndexDocument)
                ?? throw new FormatException("The index is empty.");
            return document.ToIndex();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or FormatException)
        {
            this.LogUnreadable(exception.GetType().Name);
            return null;
        }
    }

    /// <inheritdoc />
    public ValueTask SaveAsync(LocalIndex index, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(index);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(LocalIndexDocument.From(index), StorageJsonContext.Default.LocalIndexDocument);
        return AtomicFile.WriteAsync(this._layout.Root, this._layout.IndexPath, bytes, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The local index is unreadable ({Error}); a full scan is needed.")]
    private partial void LogUnreadable(string error);
}
