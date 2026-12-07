// <copyright file="CatalogModels.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.MuControl.Models;

/// <summary>
/// An online player summary.
/// </summary>
public sealed record OnlinePlayerResponse(
    int ServerId,
    string CharacterName,
    string? AccountName,
    string? CharacterClass,
    int Level,
    int MasterLevel,
    int MapId,
    string? MapName,
    byte X,
    byte Y,
    uint CurrentHealth,
    uint MaximumHealth,
    uint CurrentMana,
    uint MaximumMana,
    [property: JsonConverter(typeof(MUnique.OpenMU.Interfaces.Serialization.CanonicalUnsigned64JsonConverter))] ulong CurrentMoney,
    [property: JsonConverter(typeof(MUnique.OpenMU.Interfaces.Serialization.CanonicalUnsigned64JsonConverter))] ulong MaximumInventoryMoney);

/// <summary>
/// An item catalog entry.
/// </summary>
public sealed record ItemCatalogEntryResponse(
    Guid DefinitionId,
    byte Group,
    short Number,
    string Name,
    byte Width,
    byte Height,
    byte MaximumItemLevel,
    byte BaseDurability,
    bool IsStackable,
    bool IsCoreJewel,
    byte StackCapacity,
    bool HasLuck,
    bool HasSkill,
    bool HasOption,
    byte ExcellentOptionCount,
    byte MaxExcellentOptions,
    IReadOnlyList<int> AncientDiscriminators,
    byte WingOptionCount,
    byte MaxSockets,
    IReadOnlyList<int> SocketElements);

/// <summary>
/// A monster catalog entry.
/// </summary>
public sealed record MonsterCatalogEntryResponse(
    Guid DefinitionId,
    short Number,
    string Name,
    string ObjectKind,
    int Level,
    int MaximumHealth,
    byte AttackRange,
    byte MoveRange,
    IReadOnlyList<MonsterNaturalSpawnResponse>? NaturalSpawns);

/// <summary>
/// A configured spawn area of a monster, i.e. one of the places where it naturally spawns.
/// </summary>
public sealed record MonsterNaturalSpawnResponse(
    short MapNumber,
    string MapName,
    byte X1,
    byte X2,
    byte Y1,
    byte Y2,
    short Quantity,
    string SpawnTrigger);

/// <summary>
/// A manageable server summary.
/// </summary>
public sealed record ManagementServerResponse(
    int ServerId,
    string Description,
    MUnique.OpenMU.Interfaces.ServerState State,
    int CurrentConnections,
    int MaximumConnections);

/// <summary>
/// A server lifecycle action response.
/// </summary>
public sealed record ManagementServerActionResponse(
    string Action,
    int ServerId,
    MUnique.OpenMU.Interfaces.ServerState State);
