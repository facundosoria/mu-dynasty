// <copyright file="MapModels.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.MuControl.Models;

/// <summary>
/// A configured game map, used to populate the map selectors of the live map and the spot editor.
/// </summary>
public sealed record MapSummaryResponse(
    short Number,
    int Discriminator,
    string Name,
    int SpawnAreaCount,
    IReadOnlyList<MapLiveStateResponse>? Live);

/// <summary>
/// The state of an instantiated game map on one game server.
/// </summary>
public sealed record MapLiveStateResponse(int ServerId, int PlayerCount, int NpcCount);

/// <summary>
/// The terrain of a game map, rendered as a PNG image.
/// </summary>
/// <remarks>
/// The image is transposed relative to the game coordinates: the horizontal pixel axis is the game
/// y coordinate and the vertical pixel axis is the game x coordinate.
/// </remarks>
public sealed record MapTerrainResponse(
    short MapNumber,
    int Discriminator,
    string Name,
    int Width,
    int Height,
    string PngBase64);

/// <summary>
/// A snapshot of the objects which are currently on a game map.
/// </summary>
public sealed record MapObjectsResponse(
    int ServerId,
    short MapNumber,
    string MapName,
    IReadOnlyList<MapPlayerObjectResponse>? Players,
    IReadOnlyList<MapNpcObjectResponse>? Npcs,
    MapObjectCountsResponse? Counts);

/// <summary>
/// A player on a live map.
/// </summary>
public sealed record MapPlayerObjectResponse(
    int Id,
    string Name,
    byte X,
    byte Y,
    string Direction,
    int Level,
    string? CharacterClass,
    uint CurrentHealth,
    uint MaximumHealth);

/// <summary>
/// A non-player character on a live map.
/// </summary>
public sealed record MapNpcObjectResponse(
    int Id,
    short MonsterNumber,
    string Name,
    byte X,
    byte Y,
    string Direction,
    string ObjectKind,
    bool IsInvasion,
    uint CurrentHealth,
    uint MaximumHealth);

/// <summary>
/// The object counts of a live map.
/// </summary>
public sealed record MapObjectCountsResponse(int Players, int Monsters, int InvasionMonsters, int Npcs);

/// <summary>
/// A configured monster spawn area of a game map.
/// </summary>
public sealed record MapSpawnAreaResponse(
    Guid Id,
    short MonsterNumber,
    string MonsterName,
    int MonsterLevel,
    byte X1,
    byte X2,
    byte Y1,
    byte Y2,
    short Quantity,
    string Direction,
    string SpawnTrigger,
    byte WaveNumber,
    int? MaximumHealthOverride);
