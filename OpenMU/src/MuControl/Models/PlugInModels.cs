// <copyright file="PlugInModels.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.MuControl.Models;

/// <summary>
/// A plugin known to the running game servers.
/// </summary>
public sealed record PlugInResponse(
    string TypeId,
    string Name,
    string? Description,
    string? TypeName,
    string? ExtensionPointName,
    string? ExtensionPointDescription,
    bool IsActive,
    bool HasCustomConfiguration,
    string? ConfigurationTypeName);

/// <summary>
/// The raw custom configuration of a plugin.
/// </summary>
public sealed record PlugInConfigurationResponse(
    string TypeId,
    string Name,
    string? ConfigurationTypeName,
    string? Configuration);

/// <summary>
/// Response of a plugin configuration change.
/// </summary>
public sealed record PlugInConfigurationChangeResponse(
    string Action,
    string TypeId,
    string Name,
    string? ConfigurationTypeName);
