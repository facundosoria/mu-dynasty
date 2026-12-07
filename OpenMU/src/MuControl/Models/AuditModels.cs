// <copyright file="AuditModels.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.MuControl.Models;

/// <summary>
/// Audit event DTO.
/// </summary>
public sealed record AuditEventDto(
    DateTimeOffset StartedAtUtc,
    DateTimeOffset CompletedAtUtc,
    string RequestId,
    string Actor,
    string Action,
    string Target,
    string Result,
    string IdempotencyKey,
    string Reason,
    bool DryRun,
    int StatusCode,
    object? Payload = null,
    object? Response = null);
