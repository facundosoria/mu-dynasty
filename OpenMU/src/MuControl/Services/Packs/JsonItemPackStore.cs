// <copyright file="JsonItemPackStore.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MUnique.OpenMU.MuControl.Models;
using MUnique.OpenMU.MuControl.Options;

namespace MUnique.OpenMU.MuControl.Services.Packs;

/// <summary>
/// File-backed item pack store: one JSON file per pack under <c>DataPath/packs</c>, following the same
/// convention as <see cref="Audit.JsonlAuditJournal"/> and <see cref="Idempotency.JsonlIdempotencyStore"/> —
/// MuControl's own state lives on disk, not in the game database.
/// </summary>
public sealed class JsonItemPackStore : IItemPackStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly string _directory;
    private readonly ILogger<JsonItemPackStore> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="JsonItemPackStore"/> class.
    /// </summary>
    public JsonItemPackStore(IOptions<MuControlRuntimeOptions> options, ILogger<JsonItemPackStore> logger)
    {
        this._directory = Path.Combine(options.Value.DataPath, "packs");
        this._logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<ItemPackDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        await this._gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var packs = new List<ItemPackDto>();
            if (!Directory.Exists(this._directory))
            {
                return packs;
            }

            foreach (var file in Directory.EnumerateFiles(this._directory, "*.json"))
            {
                var pack = await ReadPackFileAsync(file, this._logger, cancellationToken).ConfigureAwait(false);
                if (pack is not null)
                {
                    packs.Add(pack);
                }
            }

            return packs.OrderBy(pack => pack.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }
        finally
        {
            this._gate.Release();
        }
    }

    /// <inheritdoc />
    public async ValueTask<ItemPackDto?> GetAsync(Guid packId, CancellationToken cancellationToken = default)
    {
        await this._gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadPackFileAsync(this.PathFor(packId), this._logger, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            this._gate.Release();
        }
    }

    /// <inheritdoc />
    public async ValueTask<ItemPackDto> SaveAsync(ItemPackDto pack, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pack);
        var toSave = pack.Id == Guid.Empty ? pack with { Id = Guid.NewGuid() } : pack;

        await this._gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Directory.CreateDirectory(this._directory);
            await using var stream = new FileStream(this.PathFor(toSave.Id), FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough);
            await JsonSerializer.SerializeAsync(stream, toSave, SerializerOptions, cancellationToken).ConfigureAwait(false);
            return toSave;
        }
        finally
        {
            this._gate.Release();
        }
    }

    /// <inheritdoc />
    public async ValueTask<bool> DeleteAsync(Guid packId, CancellationToken cancellationToken = default)
    {
        await this._gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var path = this.PathFor(packId);
            if (!File.Exists(path))
            {
                return false;
            }

            File.Delete(path);
            return true;
        }
        finally
        {
            this._gate.Release();
        }
    }

    private string PathFor(Guid packId) => Path.Combine(this._directory, $"{packId:D}.json");

    private static async ValueTask<ItemPackDto?> ReadPackFileAsync(string path, ILogger logger, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<ItemPackDto>(stream, SerializerOptions, cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Skipping malformed item pack file {Path}.", path);
            return null;
        }
    }
}
