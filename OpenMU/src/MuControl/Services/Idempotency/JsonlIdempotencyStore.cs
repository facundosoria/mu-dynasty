// <copyright file="JsonlIdempotencyStore.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MUnique.OpenMU.MuControl.Options;

namespace MUnique.OpenMU.MuControl.Services.Idempotency;

/// <summary>
/// JSONL-backed idempotency store.
/// </summary>
public sealed class JsonlIdempotencyStore : IIdempotencyStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new MUnique.OpenMU.Interfaces.Serialization.CanonicalUnsigned64JsonConverter() },
    };

    private readonly string _path;
    private readonly ILogger<JsonlIdempotencyStore> _logger;
    private readonly ConcurrentDictionary<string, IdempotencyRecord> _records = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="JsonlIdempotencyStore"/> class.
    /// </summary>
    public JsonlIdempotencyStore(IOptions<MuControlRuntimeOptions> options, ILogger<JsonlIdempotencyStore> logger)
    {
        this._path = Path.Combine(options.Value.DataPath, "idempotency", "idempotency.jsonl");
        this._logger = logger;
        this.Load();
    }

    /// <inheritdoc />
    public ValueTask<IdempotencyRecord?> FindAsync(string action, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        this._records.TryGetValue(this.GetLookupKey(action, idempotencyKey), out var record);
        return ValueTask.FromResult(record);
    }

    /// <inheritdoc />
    public ValueTask<IdempotencyRecord?> FindAnyAsync(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        var record = this._records.Values.FirstOrDefault(value => string.Equals(value.IdempotencyKey, idempotencyKey, StringComparison.Ordinal));
        return ValueTask.FromResult(record);
    }

    /// <inheritdoc />
    public async ValueTask SaveAsync(IdempotencyRecord record, CancellationToken cancellationToken = default)
    {
        var key = this.GetLookupKey(record.Action, record.IdempotencyKey);
        await this._gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var stream = new FileStream(this._path, FileMode.Append, FileAccess.Write, FileShare.Read, 4096, FileOptions.WriteThrough);
            await JsonSerializer.SerializeAsync(stream, record, SerializerOptions, cancellationToken).ConfigureAwait(false);
            await stream.WriteAsync(new byte[] { (byte)'\n' }, cancellationToken).ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            this._records[key] = record;
        }
        finally
        {
            this._gate.Release();
        }
    }

    private void Load()
    {
        if (!File.Exists(this._path))
        {
            return;
        }

        var rewriteRequired = false;
        foreach (var line in File.ReadLines(this._path))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                var record = JsonSerializer.Deserialize<IdempotencyRecord>(line, SerializerOptions);
                if (record is null)
                {
                    rewriteRequired = true;
                    continue;
                }

                if (record.FingerprintVersion != IdempotencyRecord.CurrentFingerprintVersion)
                {
                    this._logger.LogWarning(
                        "Discarding legacy idempotency record for action {Action}; its fingerprint format is no longer trusted.",
                        record.Action);
                    rewriteRequired = true;
                    continue;
                }

                this._records[this.GetLookupKey(record.Action, record.IdempotencyKey)] = record;
            }
            catch (JsonException ex)
            {
                this._logger.LogWarning(ex, "Skipping malformed idempotency record in {Path}.", this._path);
                rewriteRequired = true;
            }
        }

        if (rewriteRequired)
        {
            this.RewriteCurrentRecords();
        }
    }

    private void RewriteCurrentRecords()
    {
        var temporaryPath = $"{this._path}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllLines(
                temporaryPath,
                this._records.Values.Select(record => JsonSerializer.Serialize(record, SerializerOptions)),
                Encoding.UTF8);
            File.Move(temporaryPath, this._path, true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private string GetLookupKey(string action, string idempotencyKey) => $"{action}:{idempotencyKey}";
}
