// <copyright file="IIdempotencyStore.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.MuControl.Services.Idempotency;

/// <summary>
/// Stores idempotency records.
/// </summary>
public interface IIdempotencyStore
{
    /// <summary>
    /// Looks up a record.
    /// </summary>
    ValueTask<IdempotencyRecord?> FindAsync(string action, string idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Looks up any record for the given idempotency key.
    /// </summary>
    ValueTask<IdempotencyRecord?> FindAnyAsync(string idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a record.
    /// </summary>
    ValueTask SaveAsync(IdempotencyRecord record, CancellationToken cancellationToken = default);
}

/// <summary>
/// Persistent idempotency record.
/// </summary>
public sealed record IdempotencyRecord(
    string Action,
    string IdempotencyKey,
    string RequestFingerprint,
    int StatusCode,
    string ResponseJson,
    string? ContentType,
    DateTimeOffset CreatedAtUtc,
    IdempotencyRecordState State,
    int FingerprintVersion)
{
    /// <summary>
    /// The current keyed fingerprint format.
    /// </summary>
    public const int CurrentFingerprintVersion = 3;
}

/// <summary>
/// The durable state of an idempotency record.
/// </summary>
public enum IdempotencyRecordState
{
    /// <summary>
    /// The action has a final response.
    /// </summary>
    Completed,

    /// <summary>
    /// The action may have started but has no final response yet.
    /// </summary>
    Pending,
}
