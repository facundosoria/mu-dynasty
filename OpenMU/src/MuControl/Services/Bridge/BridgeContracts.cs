// <copyright file="BridgeContracts.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

using MUnique.OpenMU.Interfaces;

namespace MUnique.OpenMU.MuControl.Services.Bridge;

/// <summary>
/// The management bridge constants.
/// </summary>
public static class ManagementBridgeConstants
{
    /// <summary>
    /// The route prefix of the management bridge.
    /// </summary>
    public const string RoutePrefix = "/internal/management/v1";

    /// <summary>
    /// The bridge token header name.
    /// </summary>
    public const string TokenHeaderName = "X-OpenMU-Management-Token";
}

/// <summary>
/// A structured management error response.
/// </summary>
public sealed record ManagementErrorResponse(string Code, string Message);

/// <summary>
/// A bridge call result.
/// </summary>
public sealed record BridgeCallResult<T>(
    bool Success,
    int StatusCode,
    T? Value,
    ManagementErrorResponse? Error = null,
    string? RuntimeReference = null);

/// <summary>
/// The management health response.
/// </summary>
public sealed record RuntimeManagementHealthResponse(string State, int TotalOnlinePlayers, IReadOnlyList<RuntimeManagementServerHealthResponse> Servers);

/// <summary>
/// A per-server health response.
/// </summary>
public sealed record RuntimeManagementServerHealthResponse(int ServerId, string Description, ServerState State, int OnlinePlayers, int MaximumPlayers);

/// <summary>
/// A manageable server summary.
/// </summary>
public sealed record RuntimeManagementServerResponse(int ServerId, string Description, ServerState State, int CurrentConnections, int MaximumConnections);

/// <summary>
/// A server lifecycle action response.
/// </summary>
public sealed record RuntimeManagementServerActionResponse(string Action, int ServerId, ServerState State);

/// <summary>
/// An online player summary.
/// </summary>
public sealed record RuntimeOnlinePlayerResponse(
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
    [property: System.Text.Json.Serialization.JsonConverter(typeof(MUnique.OpenMU.Interfaces.Serialization.CanonicalUnsigned64JsonConverter))] ulong CurrentMoney,
    [property: System.Text.Json.Serialization.JsonConverter(typeof(MUnique.OpenMU.Interfaces.Serialization.CanonicalUnsigned64JsonConverter))] ulong MaximumInventoryMoney);

/// <summary>
/// An item catalog entry.
/// </summary>
public sealed record RuntimeItemCatalogEntryResponse(
    Guid DefinitionId,
    byte Group,
    short Number,
    string Name,
    byte Width,
    byte Height,
    byte MaximumItemLevel,
    byte BaseDurability,
    bool IsStackable);

/// <summary>
/// A monster catalog entry.
/// </summary>
public sealed record RuntimeMonsterCatalogEntryResponse(
    Guid DefinitionId,
    short Number,
    string Name,
    string ObjectKind,
    int Level,
    int MaximumHealth,
    byte AttackRange,
    byte MoveRange);

/// <summary>
/// A reusable item specification for runtime actions.
/// </summary>
public sealed class RuntimeManagementItemRequest
{
    /// <summary>
    /// Gets or sets the item group.
    /// </summary>
    public byte Group { get; set; }

    /// <summary>
    /// Gets or sets the item number.
    /// </summary>
    public short Number { get; set; }

    /// <summary>
    /// Gets or sets the level.
    /// </summary>
    public byte Level { get; set; }

    /// <summary>
    /// Gets or sets the stack size.
    /// </summary>
    public byte Stack { get; set; } = 1;
}

/// <summary>
/// Request to drop an item near a player.
/// </summary>
public sealed class RuntimeManagementDropItemNearPlayerRequest
{
    /// <summary>
    /// Gets or sets the target player name.
    /// </summary>
    public string TargetPlayer { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the drop radius.
    /// </summary>
    public byte Radius { get; set; } = 1;

    /// <summary>
    /// Gets or sets the item specification.
    /// </summary>
    public RuntimeManagementItemRequest Item { get; set; } = new();
}

/// <summary>
/// Request to give money to a player.
/// </summary>
public sealed class RuntimeManagementGiveMoneyRequest
{
    /// <summary>
    /// Gets or sets the target player name.
    /// </summary>
    public string TargetPlayer { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the amount of money.
    /// </summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(MUnique.OpenMU.Interfaces.Serialization.CanonicalUnsigned64JsonConverter))]
    public ulong Amount { get; set; }
}

/// <summary>
/// Request to summon monsters near a player.
/// </summary>
public sealed class RuntimeManagementSummonMonsterRequest
{
    /// <summary>
    /// Gets or sets the target player name.
    /// </summary>
    public string TargetPlayer { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the monster number.
    /// </summary>
    public short MonsterNumber { get; set; }

    /// <summary>
    /// Gets or sets the monster count.
    /// </summary>
    public byte Count { get; set; } = 1;

    /// <summary>
    /// Gets or sets the radius.
    /// </summary>
    public byte Radius { get; set; } = 3;

    /// <summary>
    /// Gets or sets whether active AI is enabled.
    /// </summary>
    public bool ActiveAi { get; set; } = true;
}

/// <summary>
/// Request to teleport a player.
/// </summary>
public sealed class RuntimeManagementTeleportPlayerRequest
{
    /// <summary>
    /// Gets or sets the target player name.
    /// </summary>
    public string TargetPlayer { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the target map id.
    /// </summary>
    public ushort MapId { get; set; }

    /// <summary>
    /// Gets or sets the x coordinate.
    /// </summary>
    public byte X { get; set; }

    /// <summary>
    /// Gets or sets the y coordinate.
    /// </summary>
    public byte Y { get; set; }
}

/// <summary>
/// Request to broadcast a message.
/// </summary>
public sealed class RuntimeManagementBroadcastRequest
{
    /// <summary>
    /// Gets or sets the message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the message type.
    /// </summary>
    public MessageType MessageType { get; set; } = MessageType.GoldenCenter;
}

/// <summary>
/// Request to disconnect a player.
/// </summary>
public sealed class RuntimeManagementDisconnectPlayerRequest
{
    /// <summary>
    /// Gets or sets the target player name.
    /// </summary>
    public string TargetPlayer { get; set; } = string.Empty;
}
