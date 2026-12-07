// <copyright file="SpawnSeedWriter.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MUnique.OpenMU.MuControl.Options;
using MUnique.OpenMU.MuControl.Services.Bridge;

namespace MUnique.OpenMU.MuControl.Services.SpawnSeed;

/// <summary>
/// One row of the committed spawn-seed JSON file. Field names and casing must match
/// the spawn-seed.json file exactly, or every automatic write
/// shows up as a spurious full-file rewrite in git.
/// </summary>
public sealed record SpawnSeedRow(
    short MapNumber,
    string MapName,
    short MonsterNumber,
    string MonsterName,
    byte X,
    byte Y,
    short Qty);

/// <inheritdoc cref="ISpawnSeedWriter" />
public sealed class SpawnSeedWriter : ISpawnSeedWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    private readonly IMuControlBridgeClient _bridgeClient;
    private readonly MuControlRuntimeOptions _options;
    private readonly ILogger<SpawnSeedWriter> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="SpawnSeedWriter"/> class.
    /// </summary>
    public SpawnSeedWriter(IMuControlBridgeClient bridgeClient, IOptions<MuControlRuntimeOptions> options, ILogger<SpawnSeedWriter> logger)
    {
        this._bridgeClient = bridgeClient;
        this._options = options.Value;
        this._logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask SyncWatchedMapsAsync(CancellationToken cancellationToken = default)
    {
        var path = this._options.SpawnSeedPath;
        var watchedMaps = this._options.SpawnSeedWatchedMaps;
        if (string.IsNullOrWhiteSpace(path) || watchedMaps.Count == 0)
        {
            return;
        }

        try
        {
            await this._gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await this.SyncCoreAsync(path, watchedMaps, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                this._gate.Release();
            }
        }
        catch (Exception ex)
        {
            this._logger.LogWarning(ex, "Failed to sync spawn-seed.json at {Path}.", path);
        }
    }

    private async ValueTask SyncCoreAsync(string path, IReadOnlyList<SpawnSeedMapEntry> watchedMaps, CancellationToken cancellationToken)
    {
        var rows = await ReadExistingRowsAsync(path, this._logger, cancellationToken).ConfigureAwait(false);
        var watchedNumbers = new HashSet<short>(watchedMaps.Select(m => m.Number));
        var kept = rows.Where(r => !watchedNumbers.Contains(r.MapNumber)).ToList();

        var fetchedAny = false;
        foreach (var map in watchedMaps)
        {
            var result = await this._bridgeClient.GetMapSpawnAreasAsync(map.Number, discriminator: 0, cancellationToken).ConfigureAwait(false);
            if (!result.Success || result.Value is null)
            {
                this._logger.LogWarning(
                    "Could not refresh spawn-seed.json rows for map {MapNumber} ({MapName}): {Error}. Keeping its previous rows.",
                    map.Number,
                    map.Name,
                    result.Error?.Message);
                kept.AddRange(rows.Where(r => r.MapNumber == map.Number));
                continue;
            }

            fetchedAny = true;
            kept.AddRange(result.Value.Select(area => new SpawnSeedRow(
                map.Number,
                map.Name,
                area.MonsterNumber,
                area.MonsterName,
                area.X1,
                area.Y1,
                area.Quantity)));
        }

        if (!fetchedAny)
        {
            return;
        }

        var sorted = kept
            .OrderBy(r => r.MapNumber)
            .ThenBy(r => r.MonsterNumber)
            .ThenBy(r => r.X)
            .ThenBy(r => r.Y)
            .ToList();

        var tempPath = path + ".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
        await using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await JsonSerializer.SerializeAsync(stream, sorted, SerializerOptions, cancellationToken).ConfigureAwait(false);
        }

        File.Move(tempPath, path, overwrite: true);
        this._logger.LogInformation("Synced spawn-seed.json: {MapCount} watched map(s), {RowCount} total spot(s).", watchedMaps.Count, sorted.Count);
    }

    private static async ValueTask<List<SpawnSeedRow>> ReadExistingRowsAsync(string path, ILogger logger, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            await using var stream = File.OpenRead(path);
            var rows = await JsonSerializer.DeserializeAsync<List<SpawnSeedRow>>(stream, SerializerOptions, cancellationToken).ConfigureAwait(false);
            return rows ?? [];
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "spawn-seed.json at {Path} is malformed; starting from an empty seed instead of failing the sync.", path);
            return [];
        }
    }
}
