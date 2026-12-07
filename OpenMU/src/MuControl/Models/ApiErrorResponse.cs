// <copyright file="ApiErrorResponse.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.MuControl.Models;

/// <summary>
/// Structured error payload for the API.
/// </summary>
public sealed record ApiErrorResponse(
    string Code,
    string Message,
    IReadOnlyList<ApiFieldError>? Errors = null,
    string? RequestId = null);

/// <summary>
/// A structured validation error.
/// </summary>
public sealed record ApiFieldError(string Field, string Message);
