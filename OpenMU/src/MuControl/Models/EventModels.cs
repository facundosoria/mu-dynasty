// <copyright file="EventModels.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.MuControl.Models;

/// <summary>
/// A launchable game event (mini game, invasion or rate boost).
/// </summary>
public sealed record EventResponse(
    string Key,
    string Name,
    string? Description,
    string Category,
    IReadOnlyList<int> ActiveServerIds,
    bool IsActive,
    bool SupportsSchedule,
    EventScheduleResponse? Schedule,
    double? DurationMinutes,
    string? StartMessage,
    string? EndMessage,
    double? Multiplier);

/// <summary>
/// The configured schedule of a game event. All times are UTC.
/// </summary>
public sealed record EventScheduleResponse(
    IReadOnlyList<string> Times,
    IReadOnlyList<string> DaysOfWeek,
    double? IntervalHours,
    string? StartTime);

/// <summary>
/// Response of an event schedule change.
/// </summary>
public sealed record EventScheduleChangeResponse(
    string Action,
    string Key,
    string Name,
    EventScheduleResponse Schedule,
    double? DurationMinutes,
    double? Multiplier);

/// <summary>
/// Response of a plugin enable/disable change.
/// </summary>
public sealed record PlugInEnabledActionResponse(
    string Action,
    string TypeId,
    string Name,
    bool IsActive);

/// <summary>
/// Response of a force-started game event.
/// </summary>
public sealed record EventStartActionResponse(
    string Action,
    string Key,
    string Name,
    IReadOnlyList<int> ServerIds);

/// <summary>
/// Response of a live server capacity change.
/// </summary>
public sealed record ServerCapacityActionResponse(
    string Action,
    int ServerId,
    int MaximumPlayers);

/// <summary>
/// Response of a force-started rate boost event (experience or drop rate).
/// </summary>
public sealed record RateBoostActionResponse(
    string Action,
    string Kind,
    IReadOnlyList<int> ServerIds,
    double PercentIncrease,
    double DurationHours,
    string Message);
