// <copyright file="HealthResponse.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.MuControl.Models;

/// <summary>
/// Health response for the MuControl service.
/// </summary>
public sealed record HealthResponse(
    string Status,
    DateTimeOffset CheckedAtUtc,
    RuntimeDependencyStatus Runtime,
    string DataPath);

/// <summary>
/// Runtime dependency status.
/// </summary>
public sealed record RuntimeDependencyStatus(bool Available, int? StatusCode, string? Message);
