// <copyright file="CapabilitiesResponse.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.MuControl.Models;

/// <summary>
/// The JSON capabilities document.
/// </summary>
public sealed record CapabilitiesResponse(
    string Service,
    string Version,
    IReadOnlyList<string> ReadEndpoints,
    IReadOnlyList<string> MutationEndpoints,
    IReadOnlyList<string> RequiredHeaders,
    IReadOnlyList<string> EnvironmentVariables,
    string LegacyAdminUrl = "");
