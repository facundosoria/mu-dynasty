// <copyright file="JsonlAuditJournal.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

using Microsoft.Extensions.Options;
using MUnique.OpenMU.MuControl.Models;
using MUnique.OpenMU.MuControl.Options;
using Microsoft.Extensions.Logging;

namespace MUnique.OpenMU.MuControl.Services.Audit;

/// <summary>
/// JSONL audit journal.
/// </summary>
public sealed class JsonlAuditJournal : IAuditJournal
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new MUnique.OpenMU.Interfaces.Serialization.CanonicalUnsigned64JsonConverter() },
    };

    private readonly string _path;
    private readonly ILogger<JsonlAuditJournal> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="JsonlAuditJournal"/> class.
    /// </summary>
    public JsonlAuditJournal(IOptions<MuControlRuntimeOptions> options, ILogger<JsonlAuditJournal> logger)
    {
        this._path = Path.Combine(options.Value.DataPath, "audit", "audit.jsonl");
        this._logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask AppendAsync(AuditEventDto entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        await this._gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var stream = new FileStream(this._path, FileMode.Append, FileAccess.Write, FileShare.Read, 4096, FileOptions.WriteThrough);
            await JsonSerializer.SerializeAsync(stream, entry, SerializerOptions, cancellationToken).ConfigureAwait(false);
            await stream.WriteAsync(new byte[] { (byte)'\n' }, cancellationToken).ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            this._gate.Release();
        }
    }

    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<AuditEventDto>> ReadRecentAsync(int limit, string? idempotencyKey = null, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(this._path))
        {
            return [];
        }

        var lines = await File.ReadAllLinesAsync(this._path, cancellationToken).ConfigureAwait(false);
        var results = new List<AuditEventDto>(Math.Min(lines.Length, limit));
        var candidateLines = idempotencyKey is null
            ? lines.Reverse().Take(limit).Reverse()
            : lines;
        foreach (var line in candidateLines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                var entry = JsonSerializer.Deserialize<AuditEventDto>(line, SerializerOptions);
                if (entry is not null
                    && (idempotencyKey is null || string.Equals(entry.IdempotencyKey, idempotencyKey, StringComparison.Ordinal)))
                {
                    results.Add(entry);
                }
            }
            catch (JsonException ex)
            {
                this._logger.LogWarning(ex, "Skipping malformed audit record in {Path}.", this._path);
            }
        }

        if (idempotencyKey is not null && results.Count > limit)
        {
            results.RemoveRange(0, results.Count - limit);
        }

        return results;
    }
}
