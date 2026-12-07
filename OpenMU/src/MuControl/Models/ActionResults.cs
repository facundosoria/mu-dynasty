// <copyright file="ActionResults.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.MuControl.Models;

/// <summary>
/// Structured response for a mutating action.
/// </summary>
public sealed record MuControlActionResult(
    string Action,
    bool DryRun,
    bool Applied,
    string RequestId,
    string IdempotencyKey,
    object? Data = null,
    string? Message = null);
