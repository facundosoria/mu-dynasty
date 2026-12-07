// <copyright file="IAuditJournal.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

using MUnique.OpenMU.MuControl.Models;

namespace MUnique.OpenMU.MuControl.Services.Audit;

/// <summary>
/// Stores audit events durably.
/// </summary>
public interface IAuditJournal
{
    /// <summary>
    /// Appends an entry.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A value task.</returns>
    ValueTask AppendAsync(AuditEventDto entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads recent entries.
    /// </summary>
    /// <param name="limit">The maximum number of entries.</param>
    /// <param name="idempotencyKey">An optional exact-match idempotency key filter.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The recent entries.</returns>
    ValueTask<IReadOnlyList<AuditEventDto>> ReadRecentAsync(int limit, string? idempotencyKey = null, CancellationToken cancellationToken = default);
}
