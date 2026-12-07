// <copyright file="IMuControlBridgeClient.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

using System.Text.Json.Nodes;
using MUnique.OpenMU.MuControl.Models;
using MUnique.OpenMU.MuControl.Requests;

namespace MUnique.OpenMU.MuControl.Services.Bridge;

/// <summary>
/// Bridge client for the OpenMU runtime.
/// </summary>
public interface IMuControlBridgeClient
{
    /// <summary>
    /// Checks runtime health.
    /// </summary>
    ValueTask<BridgeCallResult<RuntimeManagementHealthResponse>> GetRuntimeHealthAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the manageable servers.
    /// </summary>
    ValueTask<BridgeCallResult<IReadOnlyList<ManagementServerResponse>>> GetServersAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the online players.
    /// </summary>
    ValueTask<BridgeCallResult<IReadOnlyList<OnlinePlayerResponse>>> GetOnlinePlayersAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets item catalog entries.
    /// </summary>
    ValueTask<BridgeCallResult<IReadOnlyList<ItemCatalogEntryResponse>>> GetItemsAsync(string? query, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets monster catalog entries.
    /// </summary>
    ValueTask<BridgeCallResult<IReadOnlyList<MonsterCatalogEntryResponse>>> GetMonstersAsync(string? query, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the configured game maps, including the state of the instantiated ones.
    /// </summary>
    ValueTask<BridgeCallResult<IReadOnlyList<MapSummaryResponse>>> GetMapsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the terrain of a game map, rendered as a PNG image.
    /// </summary>
    ValueTask<BridgeCallResult<MapTerrainResponse>> GetMapTerrainAsync(int serverId, short mapNumber, int? discriminator, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a snapshot of the objects which are currently on a game map.
    /// </summary>
    ValueTask<BridgeCallResult<MapObjectsResponse>> GetMapObjectsAsync(int serverId, short mapNumber, int? discriminator, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the configured monster spawn areas of a game map.
    /// </summary>
    ValueTask<BridgeCallResult<IReadOnlyList<MapSpawnAreaResponse>>> GetMapSpawnAreasAsync(short mapNumber, int? discriminator, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a persistent monster spawn area on a game map.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> CreateSpawnAreaAsync(CreateSpawnAreaRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a monster spawn area.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> DeleteSpawnAreaAsync(Guid spawnAreaId, DeleteSpawnAreaRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves an existing monster spawn area to a new center, keeping its identity.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> MoveSpawnAreaAsync(Guid spawnAreaId, MoveSpawnAreaRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes every live monster from a game map.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> ClearMapMonstersAsync(ClearMapMonstersRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a single live monster from a game map.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> RemoveMonsterAsync(RemoveMonsterRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets account records.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> GetAccountsAsync(string? query, int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets log entries.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> GetLogsAsync(int limit, string? level, string? query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Drops an item near a player.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> DropItemNearPlayerAsync(DropItemNearPlayerRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the current contents of a character's inventory or vault (online or offline).
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> GetCharacterStorageAsync(string characterName, string storage, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new character on an existing account, at an arbitrary class, level and reset count.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> CreateCharacterAsync(CreateCharacterRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an item, with every possible option, directly into a character's inventory or vault.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> AddCharacterItemAsync(CharacterItemRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a single item from a character's inventory or vault.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> RemoveCharacterItemAsync(RemoveCharacterItemRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gives money to a player.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> GiveMoneyAsync(GiveMoneyRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Summons a monster near a player.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> SummonMonsterAsync(SummonMonsterRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Teleports a player.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> TeleportAsync(TeleportRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Broadcasts a message.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> BroadcastAsync(BroadcastRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Disconnects a player.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> DisconnectAsync(DisconnectRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates an account.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> CreateAccountAsync(CreateAccountRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes an account state.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> ChangeAccountStateAsync(string loginName, ChangeAccountStateRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes an account password.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> ChangeAccountPasswordAsync(string loginName, ChangeAccountPasswordRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an account using the legacy combined request shape.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> UpdateAccountAsync(UpdateAccountRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts a server.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> StartServerAsync(int serverId, bool dryRun, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops a server.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> StopServerAsync(int serverId, bool dryRun, CancellationToken cancellationToken = default);

    /// <summary>
    /// Restarts a server.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> RestartServerAsync(int serverId, bool dryRun, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets the live player capacity of a server.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> SetServerCapacityAsync(int serverId, int maximumPlayers, bool dryRun, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the launchable game events (mini games and invasions).
    /// </summary>
    ValueTask<BridgeCallResult<IReadOnlyList<EventResponse>>> GetEventsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Force-starts a game event.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> StartEventAsync(string key, int? serverId, bool dryRun, CancellationToken cancellationToken = default);

    /// <summary>
    /// Force-starts an experience rate boost event.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> StartExperienceBoostAsync(RateBoostRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Force-starts a drop rate boost event.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> StartDropRateBoostAsync(RateBoostRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Enables or disables a game event.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> SetEventEnabledAsync(string key, PlugInEnabledRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the schedule of a game event.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> SetEventScheduleAsync(string key, EventScheduleRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets every plugin known to the running game servers.
    /// </summary>
    ValueTask<BridgeCallResult<IReadOnlyList<PlugInResponse>>> GetPlugInsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the raw custom configuration of a plugin.
    /// </summary>
    ValueTask<BridgeCallResult<PlugInConfigurationResponse>> GetPlugInConfigurationAsync(string typeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Enables or disables a plugin.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> SetPlugInEnabledAsync(string typeId, PlugInEnabledRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the raw custom configuration of a plugin.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> SetPlugInConfigurationAsync(string typeId, PlugInConfigurationRequest request, CancellationToken cancellationToken = default);
}
