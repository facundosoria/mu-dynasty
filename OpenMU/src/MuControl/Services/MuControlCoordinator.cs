// <copyright file="MuControlCoordinator.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MUnique.OpenMU.MuControl.Models;
using MUnique.OpenMU.MuControl.Options;
using MUnique.OpenMU.MuControl.Requests;
using MUnique.OpenMU.MuControl.Services.Audit;
using MUnique.OpenMU.MuControl.Services.Bridge;
using MUnique.OpenMU.MuControl.Services.Idempotency;
using MUnique.OpenMU.MuControl.Services.Packs;
using MUnique.OpenMU.MuControl.Services.SpawnSeed;

namespace MUnique.OpenMU.MuControl.Services;

/// <summary>
/// Coordinates validation, idempotency, audit, and bridge calls.
/// </summary>
public interface IMuControlCoordinator
{
    /// <summary>
    /// Gets the health response.
    /// </summary>
    ValueTask<HealthResponse> GetHealthAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the capabilities response.
    /// </summary>
    CapabilitiesResponse GetCapabilities();

    /// <summary>
    /// Gets recent audit entries.
    /// </summary>
    ValueTask<IReadOnlyList<AuditEventDto>> GetAuditAsync(int limit, string? idempotencyKey = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets server summaries.
    /// </summary>
    ValueTask<BridgeCallResult<IReadOnlyList<ManagementServerResponse>>> GetServersAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets online players.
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
    /// Gets the configured game maps.
    /// </summary>
    ValueTask<BridgeCallResult<IReadOnlyList<MapSummaryResponse>>> GetMapsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the terrain of a game map.
    /// </summary>
    ValueTask<BridgeCallResult<MapTerrainResponse>> GetMapTerrainAsync(int serverId, short mapNumber, int? discriminator, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a snapshot of the objects on a game map.
    /// </summary>
    ValueTask<BridgeCallResult<MapObjectsResponse>> GetMapObjectsAsync(int serverId, short mapNumber, int? discriminator, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the configured monster spawn areas of a game map.
    /// </summary>
    ValueTask<BridgeCallResult<IReadOnlyList<MapSpawnAreaResponse>>> GetMapSpawnAreasAsync(short mapNumber, int? discriminator, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a persistent monster spawn area on a game map.
    /// </summary>
    ValueTask<ActionExecutionOutcome> CreateSpawnAreaAsync(CreateSpawnAreaRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a monster spawn area.
    /// </summary>
    ValueTask<ActionExecutionOutcome> DeleteSpawnAreaAsync(Guid spawnAreaId, DeleteSpawnAreaRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves an existing monster spawn area to a new center, keeping its identity.
    /// </summary>
    ValueTask<ActionExecutionOutcome> MoveSpawnAreaAsync(Guid spawnAreaId, MoveSpawnAreaRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes every live monster from a game map.
    /// </summary>
    ValueTask<ActionExecutionOutcome> ClearMapMonstersAsync(ClearMapMonstersRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a single live monster from a game map.
    /// </summary>
    ValueTask<ActionExecutionOutcome> RemoveMonsterAsync(RemoveMonsterRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets accounts.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> GetAccountsAsync(string? query, int offset, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets log entries.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> GetLogsAsync(int limit, string? level, string? query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets log tail entries.
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> GetLogsTailAsync(int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates an account.
    /// </summary>
    ValueTask<ActionExecutionOutcome> CreateAccountAsync(CreateAccountRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes an account state.
    /// </summary>
    ValueTask<ActionExecutionOutcome> ChangeAccountStateAsync(string loginName, ChangeAccountStateRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes an account password.
    /// </summary>
    ValueTask<ActionExecutionOutcome> ChangeAccountPasswordAsync(string loginName, ChangeAccountPasswordRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an account.
    /// </summary>
    ValueTask<ActionExecutionOutcome> UpdateAccountAsync(UpdateAccountRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a drop item action.
    /// </summary>
    ValueTask<ActionExecutionOutcome> DropItemNearPlayerAsync(DropItemNearPlayerRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the current contents of a character's inventory or vault (online or offline).
    /// </summary>
    ValueTask<BridgeCallResult<JsonNode?>> GetCharacterStorageAsync(string characterName, string storage, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new character on an existing account, at an arbitrary class, level and reset count.
    /// </summary>
    ValueTask<ActionExecutionOutcome> CreateCharacterAsync(CreateCharacterRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an item, with every possible option, directly into a character's inventory or vault.
    /// </summary>
    ValueTask<ActionExecutionOutcome> AddCharacterItemAsync(CharacterItemRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a single item from a character's inventory or vault.
    /// </summary>
    ValueTask<ActionExecutionOutcome> RemoveCharacterItemAsync(RemoveCharacterItemRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists every saved item pack.
    /// </summary>
    ValueTask<IReadOnlyList<ItemPackDto>> GetItemPacksAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves (creates or updates) an item pack.
    /// </summary>
    ValueTask<ActionExecutionOutcome> SaveItemPackAsync(SaveItemPackRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes an item pack.
    /// </summary>
    ValueTask<ActionExecutionOutcome> DeleteItemPackAsync(Guid packId, DeleteItemPackRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies every item of a saved pack to a character's inventory or vault.
    /// </summary>
    ValueTask<ActionExecutionOutcome> ApplyItemPackAsync(ApplyItemPackRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a give money action.
    /// </summary>
    ValueTask<ActionExecutionOutcome> GiveMoneyAsync(GiveMoneyRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a summon monster action.
    /// </summary>
    ValueTask<ActionExecutionOutcome> SummonMonsterAsync(SummonMonsterRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a teleport action.
    /// </summary>
    ValueTask<ActionExecutionOutcome> TeleportAsync(TeleportRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a broadcast action.
    /// </summary>
    ValueTask<ActionExecutionOutcome> BroadcastAsync(BroadcastRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a disconnect action.
    /// </summary>
    ValueTask<ActionExecutionOutcome> DisconnectAsync(DisconnectRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts a server.
    /// </summary>
    ValueTask<ActionExecutionOutcome> StartServerAsync(int serverId, bool dryRun, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops a server.
    /// </summary>
    ValueTask<ActionExecutionOutcome> StopServerAsync(int serverId, bool dryRun, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Restarts a server.
    /// </summary>
    ValueTask<ActionExecutionOutcome> RestartServerAsync(int serverId, bool dryRun, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets the live player capacity of a server.
    /// </summary>
    ValueTask<ActionExecutionOutcome> SetServerCapacityAsync(int serverId, int maximumPlayers, bool dryRun, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the launchable game events (mini games and invasions).
    /// </summary>
    ValueTask<BridgeCallResult<IReadOnlyList<EventResponse>>> GetEventsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Force-starts a game event.
    /// </summary>
    ValueTask<ActionExecutionOutcome> StartEventAsync(string key, int? serverId, bool dryRun, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Force-starts an experience rate boost event.
    /// </summary>
    ValueTask<ActionExecutionOutcome> StartExperienceBoostAsync(RateBoostRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Force-starts a drop rate boost event.
    /// </summary>
    ValueTask<ActionExecutionOutcome> StartDropRateBoostAsync(RateBoostRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Enables or disables a game event.
    /// </summary>
    ValueTask<ActionExecutionOutcome> SetEventEnabledAsync(string key, PlugInEnabledRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the schedule of a game event.
    /// </summary>
    ValueTask<ActionExecutionOutcome> SetEventScheduleAsync(string key, EventScheduleRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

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
    ValueTask<ActionExecutionOutcome> SetPlugInEnabledAsync(string typeId, PlugInEnabledRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the raw custom configuration of a plugin.
    /// </summary>
    ValueTask<ActionExecutionOutcome> SetPlugInConfigurationAsync(string typeId, PlugInConfigurationRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default);
}

/// <summary>
/// The execution result for a mutating action.
/// </summary>
public sealed record ActionExecutionOutcome(int StatusCode, object Payload);

/// <summary>
/// Implementation of the control coordinator.
/// </summary>
public sealed class MuControlCoordinator : IMuControlCoordinator
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();
    private readonly IMuControlBridgeClient _bridgeClient;
    private readonly IAuditJournal _auditJournal;
    private readonly IIdempotencyStore _idempotencyStore;
    private readonly IItemPackStore _itemPackStore;
    private readonly ISpawnSeedWriter _spawnSeedWriter;
    private readonly MuControlRuntimeOptions _options;
    private readonly ILogger<MuControlCoordinator> _logger;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new(StringComparer.Ordinal);
    private readonly byte[] _idempotencyHmacKey;

    /// <summary>
    /// Initializes a new instance of the <see cref="MuControlCoordinator"/> class.
    /// </summary>
    public MuControlCoordinator(
        IMuControlBridgeClient bridgeClient,
        IAuditJournal auditJournal,
        IIdempotencyStore idempotencyStore,
        IItemPackStore itemPackStore,
        ISpawnSeedWriter spawnSeedWriter,
        IOptions<MuControlRuntimeOptions> options,
        ILogger<MuControlCoordinator> logger)
    {
        this._bridgeClient = bridgeClient;
        this._auditJournal = auditJournal;
        this._idempotencyStore = idempotencyStore;
        this._itemPackStore = itemPackStore;
        this._spawnSeedWriter = spawnSeedWriter;
        this._options = options.Value;
        this._logger = logger;
        this._idempotencyHmacKey = Encoding.UTF8.GetBytes(this._options.IdempotencyHmacKey);
    }

    /// <inheritdoc />
    public async ValueTask<HealthResponse> GetHealthAsync(CancellationToken cancellationToken = default)
    {
        var runtime = await this._bridgeClient.GetRuntimeHealthAsync(cancellationToken).ConfigureAwait(false);
        var status = runtime.Success ? "healthy" : "degraded";
        return new HealthResponse(status, DateTimeOffset.UtcNow, new RuntimeDependencyStatus(runtime.Success, runtime.StatusCode, runtime.Error?.Message), this._options.DataPath);
    }

    /// <inheritdoc />
    public CapabilitiesResponse GetCapabilities()
    {
        return new CapabilitiesResponse(
            "MuControl",
            "v1",
            new[]
            {
                "GET /api/v1/health",
                "GET /api/v1/meta/capabilities",
                "GET /api/v1/servers",
                "GET /api/v1/players/online",
                "GET /api/v1/catalog/items",
                "GET /api/v1/catalog/monsters",
                "GET /api/v1/maps",
                "GET /api/v1/maps/{serverId}/{mapNumber}/terrain",
                "GET /api/v1/maps/{serverId}/{mapNumber}/objects",
                "GET /api/v1/maps/{mapNumber}/spawn-areas",
                "GET /api/v1/accounts",
                "GET /api/v1/logs",
                "GET /api/v1/audit",
                "GET /api/v1/events",
                "GET /api/v1/plugins",
                "GET /api/v1/plugins/{typeId}/configuration",
            },
            new[]
            {
                "POST /api/v1/accounts",
                "POST /api/v1/accounts/{loginName}/state",
                "POST /api/v1/accounts/{loginName}/password",
                "POST /api/v1/actions/drop-item-near-player",
                "POST /api/v1/actions/create-character",
                "POST /api/v1/actions/add-character-item",
                "POST /api/v1/actions/remove-character-item",
                "POST /api/v1/actions/give-money",
                "POST /api/v1/actions/summon-monster",
                "POST /api/v1/actions/teleport",
                "POST /api/v1/actions/broadcast",
                "POST /api/v1/actions/disconnect",
                "POST /api/v1/maps/spawn-areas",
                "POST /api/v1/maps/spawn-areas/{spawnAreaId}/delete",
                "POST /api/v1/maps/spawn-areas/{spawnAreaId}/move",
                "POST /api/v1/maps/clear-monsters",
                "POST /api/v1/maps/remove-monster",
                "POST /api/v1/servers/{serverId}/start",
                "POST /api/v1/servers/{serverId}/stop",
                "POST /api/v1/servers/{serverId}/restart",
                "POST /api/v1/servers/{serverId}/capacity",
                "POST /api/v1/events/{key}/start",
                "POST /api/v1/events/experience-boost/start",
                "POST /api/v1/events/drop-rate-boost/start",
                "POST /api/v1/events/{key}/enabled",
                "POST /api/v1/events/{key}/schedule",
                "POST /api/v1/plugins/{typeId}/enabled",
                "POST /api/v1/plugins/{typeId}/configuration",
            },
            new[]
            {
                "Authorization: Bearer <operator token>",
                "Idempotency-Key: <uuid>",
                "X-MuControl-Reason: 3-200 chars",
            },
            new[]
            {
                "OPENMU_RUNTIME_URL",
                "OPENMU_MANAGEMENT_TOKEN",
                "MUCONTROL_OPERATOR_TOKEN",
                "MUCONTROL_IDEMPOTENCY_HMAC_KEY",
                "MUCONTROL_DATA_PATH",
                "MUCONTROL_LEGACY_ADMIN_URL",
            },
            this._options.LegacyAdminUrl);
    }

    /// <inheritdoc />
    public ValueTask<IReadOnlyList<AuditEventDto>> GetAuditAsync(int limit, string? idempotencyKey = null, CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 500);
        return this._auditJournal.ReadRecentAsync(limit, idempotencyKey, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<ManagementServerResponse>>> GetServersAsync(CancellationToken cancellationToken = default)
    {
        return this._bridgeClient.GetServersAsync(cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<OnlinePlayerResponse>>> GetOnlinePlayersAsync(CancellationToken cancellationToken = default)
    {
        return this._bridgeClient.GetOnlinePlayersAsync(cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<ItemCatalogEntryResponse>>> GetItemsAsync(string? query, int limit, CancellationToken cancellationToken = default)
    {
        return this._bridgeClient.GetItemsAsync(query, limit, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<MonsterCatalogEntryResponse>>> GetMonstersAsync(string? query, int limit, CancellationToken cancellationToken = default)
    {
        return this._bridgeClient.GetMonstersAsync(query, limit, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<MapSummaryResponse>>> GetMapsAsync(CancellationToken cancellationToken = default)
    {
        return this._bridgeClient.GetMapsAsync(cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<MapTerrainResponse>> GetMapTerrainAsync(int serverId, short mapNumber, int? discriminator, CancellationToken cancellationToken = default)
    {
        return this._bridgeClient.GetMapTerrainAsync(serverId, mapNumber, discriminator, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<MapObjectsResponse>> GetMapObjectsAsync(int serverId, short mapNumber, int? discriminator, CancellationToken cancellationToken = default)
    {
        return this._bridgeClient.GetMapObjectsAsync(serverId, mapNumber, discriminator, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<MapSpawnAreaResponse>>> GetMapSpawnAreasAsync(short mapNumber, int? discriminator, CancellationToken cancellationToken = default)
    {
        return this._bridgeClient.GetMapSpawnAreasAsync(mapNumber, discriminator, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> CreateSpawnAreaAsync(CreateSpawnAreaRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync(
            "create-spawn-area",
            idempotencyKey,
            reason,
            request,
            () => this._bridgeClient.CreateSpawnAreaAsync(request, CancellationToken.None),
            cancellationToken,
            onSuccess: () => this._spawnSeedWriter.SyncWatchedMapsAsync(CancellationToken.None));
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> DeleteSpawnAreaAsync(Guid spawnAreaId, DeleteSpawnAreaRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync(
            "delete-spawn-area",
            idempotencyKey,
            reason,
            new DeleteSpawnAreaMutationRequest(spawnAreaId, request.DryRun),
            () => this._bridgeClient.DeleteSpawnAreaAsync(spawnAreaId, request, CancellationToken.None),
            cancellationToken,
            onSuccess: () => this._spawnSeedWriter.SyncWatchedMapsAsync(CancellationToken.None));
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> MoveSpawnAreaAsync(Guid spawnAreaId, MoveSpawnAreaRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync(
            "move-spawn-area",
            idempotencyKey,
            reason,
            new MoveSpawnAreaMutationRequest(spawnAreaId, request.CenterX, request.CenterY, request.Radius, request.DryRun),
            () => this._bridgeClient.MoveSpawnAreaAsync(spawnAreaId, request, CancellationToken.None),
            cancellationToken,
            onSuccess: () => this._spawnSeedWriter.SyncWatchedMapsAsync(CancellationToken.None));
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> ClearMapMonstersAsync(ClearMapMonstersRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("clear-map-monsters", idempotencyKey, reason, request, () => this._bridgeClient.ClearMapMonstersAsync(request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> RemoveMonsterAsync(RemoveMonsterRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("remove-monster", idempotencyKey, reason, request, () => this._bridgeClient.RemoveMonsterAsync(request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> GetAccountsAsync(string? query, int offset, int limit, CancellationToken cancellationToken = default)
    {
        return this._bridgeClient.GetAccountsAsync(query, offset, limit, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> GetLogsAsync(int limit, string? level, string? query, CancellationToken cancellationToken = default)
    {
        return this._bridgeClient.GetLogsAsync(limit, level, query, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> GetLogsTailAsync(int limit, CancellationToken cancellationToken = default)
    {
        return this.GetLogsAsync(limit, null, null, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> CreateAccountAsync(CreateAccountRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("create-account", idempotencyKey, reason, request, () => this._bridgeClient.CreateAccountAsync(request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> ChangeAccountStateAsync(string loginName, ChangeAccountStateRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync(
            "change-account-state",
            idempotencyKey,
            reason,
            new ChangeAccountStateMutationRequest(loginName, request.State, request.DryRun),
            () => this._bridgeClient.ChangeAccountStateAsync(loginName, request, CancellationToken.None),
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> ChangeAccountPasswordAsync(string loginName, ChangeAccountPasswordRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        var passwordDigest = this.ComputePasswordDigest(request.Password);
        return this.ExecuteMutationAsync(
            "change-account-password",
            idempotencyKey,
            reason,
            new ChangeAccountPasswordMutationRequest(loginName, passwordDigest, request.DryRun),
            () => this._bridgeClient.ChangeAccountPasswordAsync(loginName, request, CancellationToken.None),
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> UpdateAccountAsync(UpdateAccountRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        var hasPassword = !string.IsNullOrWhiteSpace(request.Password);
        var hasLocked = request.Locked.HasValue;
        if (hasPassword == hasLocked)
        {
            throw new MuControlValidationException(
                [
                    new ApiFieldError(nameof(UpdateAccountRequest.Password), "Specify exactly one of Password or Locked."),
                    new ApiFieldError(nameof(UpdateAccountRequest.Locked), "Specify exactly one of Password or Locked."),
                ]);
        }

        if (hasPassword)
        {
            return this.ChangeAccountPasswordAsync(request.LoginName, new ChangeAccountPasswordRequest
            {
                Password = request.Password!,
                DryRun = request.DryRun,
            }, idempotencyKey, reason, cancellationToken);
        }

        return this.ChangeAccountStateAsync(request.LoginName, new ChangeAccountStateRequest
        {
            State = request.Locked == true ? AccountState.Banned : AccountState.Normal,
            DryRun = request.DryRun,
        }, idempotencyKey, reason, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> DropItemNearPlayerAsync(DropItemNearPlayerRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("drop-item-near-player", idempotencyKey, reason, request, () => this._bridgeClient.DropItemNearPlayerAsync(request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> GetCharacterStorageAsync(string characterName, string storage, CancellationToken cancellationToken = default)
    {
        return this._bridgeClient.GetCharacterStorageAsync(characterName, storage, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> CreateCharacterAsync(CreateCharacterRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("create-character", idempotencyKey, reason, request, () => this._bridgeClient.CreateCharacterAsync(request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> AddCharacterItemAsync(CharacterItemRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("add-character-item", idempotencyKey, reason, request, () => this._bridgeClient.AddCharacterItemAsync(request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> RemoveCharacterItemAsync(RemoveCharacterItemRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("remove-character-item", idempotencyKey, reason, request, () => this._bridgeClient.RemoveCharacterItemAsync(request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<IReadOnlyList<ItemPackDto>> GetItemPacksAsync(CancellationToken cancellationToken = default)
    {
        return this._itemPackStore.ListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> SaveItemPackAsync(SaveItemPackRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("save-item-pack", idempotencyKey, reason, request, () => this.SaveItemPackLocalAsync(request), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> DeleteItemPackAsync(Guid packId, DeleteItemPackRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync(
            "delete-item-pack",
            idempotencyKey,
            reason,
            new DeleteItemPackMutationRequest(packId, request.DryRun),
            () => this.DeleteItemPackLocalAsync(packId, request.DryRun),
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> ApplyItemPackAsync(ApplyItemPackRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("apply-item-pack", idempotencyKey, reason, request, () => this.ApplyItemPackLocalAsync(request), cancellationToken);
    }

    /// <summary>
    /// Saves a pack directly against the local <see cref="IItemPackStore"/> — item packs are MuControl's
    /// own state, not game data, so this never calls the runtime bridge.
    /// </summary>
    private async ValueTask<BridgeCallResult<JsonNode?>> SaveItemPackLocalAsync(SaveItemPackRequest request)
    {
        var pack = new ItemPackDto(
            request.Id ?? Guid.Empty,
            request.Name,
            DateTimeOffset.UtcNow,
            request.Items.Select(entry => new ItemPackEntry(
                entry.DisplayName,
                entry.ItemGroup,
                entry.ItemNumber,
                entry.Level,
                entry.Durability,
                entry.Count,
                entry.Skill,
                entry.Luck,
                entry.OptionLevel,
                entry.ExcellentMask,
                entry.AncientDiscriminator,
                entry.AncientBonusLevel,
                entry.WingOption,
                entry.Sockets.Select(socket => new ItemPackSocketEntry(socket.Index, socket.Element, socket.Number, socket.Level)).ToList(),
                entry.SocketBonusNumber)).ToList());

        if (request.DryRun)
        {
            return new BridgeCallResult<JsonNode?>(true, StatusCodes.Status200OK, JsonNode.Parse(JsonSerializer.Serialize(pack, JsonOptions)), null);
        }

        var saved = await this._itemPackStore.SaveAsync(pack).ConfigureAwait(false);
        return new BridgeCallResult<JsonNode?>(true, StatusCodes.Status200OK, JsonNode.Parse(JsonSerializer.Serialize(saved, JsonOptions)), null);
    }

    private async ValueTask<BridgeCallResult<JsonNode?>> DeleteItemPackLocalAsync(Guid packId, bool dryRun)
    {
        if (dryRun)
        {
            var existing = await this._itemPackStore.GetAsync(packId).ConfigureAwait(false);
            return existing is not null
                ? new BridgeCallResult<JsonNode?>(true, StatusCodes.Status200OK, JsonNode.Parse(JsonSerializer.Serialize(existing, JsonOptions)), null)
                : new BridgeCallResult<JsonNode?>(false, StatusCodes.Status404NotFound, null, new ManagementErrorResponse("pack_not_found", $"No item pack with id '{packId}' was found."));
        }

        var deleted = await this._itemPackStore.DeleteAsync(packId).ConfigureAwait(false);
        return deleted
            ? new BridgeCallResult<JsonNode?>(true, StatusCodes.Status200OK, JsonNode.Parse(JsonSerializer.Serialize(new { packId })), null)
            : new BridgeCallResult<JsonNode?>(false, StatusCodes.Status404NotFound, null, new ManagementErrorResponse("pack_not_found", $"No item pack with id '{packId}' was found."));
    }

    /// <summary>
    /// Applies every entry of a saved pack by issuing one <see cref="IMuControlBridgeClient.AddCharacterItemAsync"/>
    /// call per item, all under the single idempotency/audit record of this "apply-item-pack" action.
    /// </summary>
    private async ValueTask<BridgeCallResult<JsonNode?>> ApplyItemPackLocalAsync(ApplyItemPackRequest request)
    {
        var pack = await this._itemPackStore.GetAsync(request.PackId).ConfigureAwait(false);
        if (pack is null)
        {
            return new BridgeCallResult<JsonNode?>(false, StatusCodes.Status404NotFound, null, new ManagementErrorResponse("pack_not_found", $"No item pack with id '{request.PackId}' was found."));
        }

        var appliedCount = 0;
        foreach (var entry in pack.Items)
        {
            var itemRequest = new CharacterItemRequest
            {
                TargetCharacter = request.TargetCharacter,
                Storage = request.Storage,
                ItemGroup = entry.ItemGroup,
                ItemNumber = entry.ItemNumber,
                Level = entry.Level,
                Durability = entry.Durability,
                Count = entry.Count,
                Skill = entry.Skill,
                Luck = entry.Luck,
                OptionLevel = entry.OptionLevel,
                ExcellentMask = entry.ExcellentMask,
                AncientDiscriminator = entry.AncientDiscriminator,
                AncientBonusLevel = entry.AncientBonusLevel,
                WingOption = entry.WingOption,
                Sockets = entry.Sockets.Select(socket => new ItemSocketRequest { Index = socket.Index, Element = socket.Element, Number = socket.Number, Level = socket.Level }).ToList(),
                SocketBonusNumber = entry.SocketBonusNumber,
                DryRun = request.DryRun,
            };

            var itemResult = await this._bridgeClient.AddCharacterItemAsync(itemRequest, CancellationToken.None).ConfigureAwait(false);
            if (!itemResult.Success)
            {
                return new BridgeCallResult<JsonNode?>(
                    false,
                    itemResult.StatusCode,
                    JsonNode.Parse(JsonSerializer.Serialize(new { packId = pack.Id, itemsApplied = appliedCount, failedItem = entry.DisplayName })),
                    itemResult.Error);
            }

            appliedCount += 1;
        }

        return new BridgeCallResult<JsonNode?>(
            true,
            StatusCodes.Status200OK,
            JsonNode.Parse(JsonSerializer.Serialize(new { packId = pack.Id, packName = pack.Name, itemsApplied = appliedCount })),
            null);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> GiveMoneyAsync(GiveMoneyRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("give-money", idempotencyKey, reason, request, () => this._bridgeClient.GiveMoneyAsync(request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> SummonMonsterAsync(SummonMonsterRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("summon-monster", idempotencyKey, reason, request, () => this._bridgeClient.SummonMonsterAsync(request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> TeleportAsync(TeleportRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("teleport", idempotencyKey, reason, request, () => this._bridgeClient.TeleportAsync(request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> BroadcastAsync(BroadcastRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("broadcast", idempotencyKey, reason, request, () => this._bridgeClient.BroadcastAsync(request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> DisconnectAsync(DisconnectRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("disconnect", idempotencyKey, reason, request, () => this._bridgeClient.DisconnectAsync(request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> StartServerAsync(int serverId, bool dryRun, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("start-server", idempotencyKey, reason, new ServerActionRequest(serverId, dryRun), () => this._bridgeClient.StartServerAsync(serverId, dryRun, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> StopServerAsync(int serverId, bool dryRun, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("stop-server", idempotencyKey, reason, new ServerActionRequest(serverId, dryRun), () => this._bridgeClient.StopServerAsync(serverId, dryRun, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> RestartServerAsync(int serverId, bool dryRun, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("restart-server", idempotencyKey, reason, new ServerActionRequest(serverId, dryRun), () => this._bridgeClient.RestartServerAsync(serverId, dryRun, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> SetServerCapacityAsync(int serverId, int maximumPlayers, bool dryRun, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("set-server-capacity", idempotencyKey, reason, new ServerCapacityActionRequest(serverId, maximumPlayers, dryRun), () => this._bridgeClient.SetServerCapacityAsync(serverId, maximumPlayers, dryRun, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<EventResponse>>> GetEventsAsync(CancellationToken cancellationToken = default)
    {
        return this._bridgeClient.GetEventsAsync(cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> StartEventAsync(string key, int? serverId, bool dryRun, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("start-event", idempotencyKey, reason, new EventStartActionRequest(key, serverId, dryRun), () => this._bridgeClient.StartEventAsync(key, serverId, dryRun, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> StartExperienceBoostAsync(RateBoostRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("start-experience-boost", idempotencyKey, reason, request, () => this._bridgeClient.StartExperienceBoostAsync(request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> StartDropRateBoostAsync(RateBoostRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("start-drop-rate-boost", idempotencyKey, reason, request, () => this._bridgeClient.StartDropRateBoostAsync(request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> SetEventEnabledAsync(string key, PlugInEnabledRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("set-event-enabled", idempotencyKey, reason, new PlugInEnabledMutationRequest(key, request.Enabled, request.DryRun), () => this._bridgeClient.SetEventEnabledAsync(key, request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> SetEventScheduleAsync(string key, EventScheduleRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("set-event-schedule", idempotencyKey, reason, new EventScheduleMutationRequest(key, request), () => this._bridgeClient.SetEventScheduleAsync(key, request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<PlugInResponse>>> GetPlugInsAsync(CancellationToken cancellationToken = default)
    {
        return this._bridgeClient.GetPlugInsAsync(cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<PlugInConfigurationResponse>> GetPlugInConfigurationAsync(string typeId, CancellationToken cancellationToken = default)
    {
        return this._bridgeClient.GetPlugInConfigurationAsync(typeId, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> SetPlugInEnabledAsync(string typeId, PlugInEnabledRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("set-plugin-enabled", idempotencyKey, reason, new PlugInEnabledMutationRequest(typeId, request.Enabled, request.DryRun), () => this._bridgeClient.SetPlugInEnabledAsync(typeId, request, CancellationToken.None), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<ActionExecutionOutcome> SetPlugInConfigurationAsync(string typeId, PlugInConfigurationRequest request, string idempotencyKey, string reason, CancellationToken cancellationToken = default)
    {
        return this.ExecuteMutationAsync("set-plugin-configuration", idempotencyKey, reason, new PlugInConfigurationMutationRequest(typeId, request.Configuration, request.DryRun), () => this._bridgeClient.SetPlugInConfigurationAsync(typeId, request, CancellationToken.None), cancellationToken);
    }

    private async ValueTask<ActionExecutionOutcome> ExecuteMutationAsync<TRequest, TBridgeResponse>(
        string action,
        string idempotencyKey,
        string reason,
        TRequest request,
        Func<ValueTask<BridgeCallResult<TBridgeResponse>>> bridgeCall,
        CancellationToken cancellationToken,
        Func<ValueTask>? onSuccess = null)
    {
        var validationErrors = ValidateRequest(action, request);
        if (validationErrors.Count > 0)
        {
            throw new MuControlValidationException(validationErrors);
        }

        var dryRun = IsDryRun(request);
        var lockKey = idempotencyKey;
        var gate = this._locks.GetOrAdd(lockKey, static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var fingerprint = this.ComputeFingerprint(action, request, reason);
            var existing = await this._idempotencyStore.FindAsync(action, idempotencyKey, cancellationToken).ConfigureAwait(false);
            if (existing is not null)
            {
                if (!string.Equals(existing.RequestFingerprint, fingerprint, StringComparison.Ordinal))
                {
                    throw new MuControlConflictException("The same idempotency key was used for a different request.");
                }

                return new ActionExecutionOutcome(existing.StatusCode, JsonNode.Parse(existing.ResponseJson) ?? new JsonObject());
            }

            var existingAcrossActions = await this._idempotencyStore.FindAnyAsync(idempotencyKey, cancellationToken).ConfigureAwait(false);
            if (existingAcrossActions is not null)
            {
                throw new MuControlConflictException("The same idempotency key was used for a different action.");
            }

            var requestId = Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture);
            var startedAt = DateTimeOffset.UtcNow;
            var pendingPayload = new
            {
                action,
                requestId,
                applied = (bool?)null,
                dryRun,
                statusCode = StatusCodes.Status409Conflict,
                error = new ManagementErrorResponse(
                    "outcome_unknown",
                    "This idempotency key has an unfinished attempt. Inspect audit and runtime state before starting a new action."),
                data = (object?)null,
            };
            await this._idempotencyStore.SaveAsync(
                new IdempotencyRecord(
                    action,
                    idempotencyKey,
                    fingerprint,
                    StatusCodes.Status409Conflict,
                    JsonSerializer.Serialize(pendingPayload, JsonOptions),
                    "application/json",
                    startedAt,
                    IdempotencyRecordState.Pending,
                    IdempotencyRecord.CurrentFingerprintVersion),
                CancellationToken.None).ConfigureAwait(false);
            await this._auditJournal.AppendAsync(new AuditEventDto(
                startedAt,
                startedAt,
                requestId,
                "operator",
                action,
                ExtractTarget(request),
                "started",
                idempotencyKey,
                reason,
                dryRun,
                StatusCodes.Status102Processing,
                SanitizeForAudit(request),
                null), CancellationToken.None).ConfigureAwait(false);

            BridgeCallResult<TBridgeResponse> bridgeResult;
            try
            {
                bridgeResult = await bridgeCall().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                this._logger.LogWarning(ex, "Bridge call failed for action {Action}.", action);
                bridgeResult = new BridgeCallResult<TBridgeResponse>(
                    false,
                    StatusCodes.Status503ServiceUnavailable,
                    default,
                    new ManagementErrorResponse("outcome_unknown", "The runtime response was lost; the action may have been applied."));
            }

            var completedAt = DateTimeOffset.UtcNow;
            var statusCode = bridgeResult.StatusCode;
            var outcomeUnknown = string.Equals(bridgeResult.Error?.Code, "outcome_unknown", StringComparison.Ordinal)
                || (!bridgeResult.Success && bridgeResult.StatusCode >= StatusCodes.Status500InternalServerError)
                || bridgeResult.Error?.Code.Contains("partial", StringComparison.OrdinalIgnoreCase) is true;
            var payload = new
            {
                action,
                requestId,
                applied = dryRun ? false : (outcomeUnknown ? (bool?)null : bridgeResult.Success),
                dryRun,
                statusCode = bridgeResult.StatusCode,
                error = bridgeResult.Error,
                data = bridgeResult.Value,
            };
            var responseJson = JsonSerializer.Serialize(payload, JsonOptions);
            await this._idempotencyStore.SaveAsync(
                new IdempotencyRecord(
                    action,
                    idempotencyKey,
                    fingerprint,
                    statusCode,
                    responseJson,
                    "application/json",
                    startedAt,
                    IdempotencyRecordState.Completed,
                    IdempotencyRecord.CurrentFingerprintVersion),
                CancellationToken.None).ConfigureAwait(false);
            await this._auditJournal.AppendAsync(new AuditEventDto(
                startedAt,
                completedAt,
                requestId,
                "operator",
                action,
                ExtractTarget(request),
                dryRun ? "preview" : (bridgeResult.Success ? "completed" : (bridgeResult.Error?.Code ?? "failed")),
                idempotencyKey,
                reason,
                dryRun,
                statusCode,
                SanitizeForAudit(request),
                payload), CancellationToken.None).ConfigureAwait(false);

            if (onSuccess is not null && !dryRun && !outcomeUnknown && bridgeResult.Success)
            {
                await onSuccess().ConfigureAwait(false);
            }

            return new ActionExecutionOutcome(statusCode, payload);
        }
        finally
        {
            gate.Release();
        }
    }

    private static string ExtractTarget<TRequest>(TRequest request)
    {
        return request switch
        {
            DropItemNearPlayerRequest value => value.TargetCharacter,
            CreateCharacterRequest value => value.CharacterName,
            CharacterItemRequest value => value.TargetCharacter,
            RemoveCharacterItemRequest value => value.TargetCharacter,
            ApplyItemPackRequest value => value.TargetCharacter,
            SaveItemPackRequest value => value.Name,
            DeleteItemPackMutationRequest value => value.PackId.ToString(),
            GiveMoneyRequest value => value.TargetCharacter,
            SummonMonsterRequest value => value.TargetCharacter,
            TeleportRequest value => value.TargetCharacter,
            DisconnectRequest value => value.TargetCharacter,
            CreateAccountRequest value => value.LoginName,
            ChangeAccountStateMutationRequest value => value.LoginName,
            ChangeAccountPasswordMutationRequest value => value.LoginName,
            UpdateAccountRequest value => value.LoginName,
            ServerActionRequest value => value.ServerId.ToString(CultureInfo.InvariantCulture),
            ServerCapacityActionRequest value => value.ServerId.ToString(CultureInfo.InvariantCulture),
            EventStartActionRequest value => value.ServerId is { } serverId ? string.Create(CultureInfo.InvariantCulture, $"{value.Key} @ server {serverId}") : value.Key,
            RateBoostRequest value => value.ServerId is { } serverId ? string.Create(CultureInfo.InvariantCulture, $"+{value.PercentIncrease}% for {value.DurationHours}h @ server {serverId}") : string.Create(CultureInfo.InvariantCulture, $"+{value.PercentIncrease}% for {value.DurationHours}h"),
            PlugInEnabledMutationRequest value => string.Create(CultureInfo.InvariantCulture, $"{value.Key} -> {(value.Enabled ? "enabled" : "disabled")}"),
            EventScheduleMutationRequest value => value.Key,
            PlugInConfigurationMutationRequest value => value.TypeId,
            CreateSpawnAreaRequest value => string.Create(CultureInfo.InvariantCulture, $"map {value.MapNumber} monster {value.MonsterNumber} @ {value.CenterX}/{value.CenterY}"),
            DeleteSpawnAreaMutationRequest value => value.SpawnAreaId.ToString(),
            MoveSpawnAreaMutationRequest value => value.SpawnAreaId.ToString(),
            ClearMapMonstersRequest value => string.Create(CultureInfo.InvariantCulture, $"server {value.ServerId} map {value.MapNumber}"),
            RemoveMonsterRequest value => string.Create(CultureInfo.InvariantCulture, $"server {value.ServerId} map {value.MapNumber} monster {value.MonsterId}"),
            _ when request is not null => request.ToString() ?? string.Empty,
            _ => string.Empty,
        };
    }

    private static object SanitizeForAudit<TRequest>(TRequest request)
    {
        return request switch
        {
            CreateAccountRequest value => new { value.LoginName, HasPassword = !string.IsNullOrWhiteSpace(value.Password), HasEmail = !string.IsNullOrWhiteSpace(value.Email), HasSecurityCode = !string.IsNullOrWhiteSpace(value.SecurityCode) },
            ChangeAccountStateMutationRequest value => new { value.LoginName, value.State },
            ChangeAccountPasswordMutationRequest value => new { value.LoginName, HasPassword = true },
            UpdateAccountRequest value => new { value.LoginName, value.Locked, HasPassword = !string.IsNullOrWhiteSpace(value.Password) },
            _ => request is null ? new { } : (object)request,
        };
    }

    private string ComputeFingerprint<TRequest>(string action, TRequest request, string reason)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new { action, request, reason }, JsonOptions);
        try
        {
            return this.ComputeKeyedHash("request-fingerprint-v2", bytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    private static List<ApiFieldError> ValidateRequest<TRequest>(string action, TRequest request)
    {
        return request switch
        {
            DropItemNearPlayerRequest value => ValidateTarget(value.TargetCharacter, "TargetCharacter")
                .Concat(value.ItemNumber is >= 0 ? [] : [new ApiFieldError(nameof(DropItemNearPlayerRequest.ItemNumber), "ItemNumber must be non-negative.")])
                .Concat(value.Count is >= 1 ? [] : [new ApiFieldError(nameof(DropItemNearPlayerRequest.Count), "Count must be at least 1.")])
                .Concat(value.Radius is >= 0 and <= 10 ? [] : [new ApiFieldError(nameof(DropItemNearPlayerRequest.Radius), "Radius must be between 0 and 10.")])
                .ToList(),
            CreateCharacterRequest value => ValidateTarget(value.LoginName, nameof(CreateCharacterRequest.LoginName))
                .Concat(ValidateTarget(value.CharacterName, nameof(CreateCharacterRequest.CharacterName)))
                .Concat(!string.IsNullOrWhiteSpace(value.CharacterClassName) || value.CharacterClassNumber is not null
                    ? []
                    : [new ApiFieldError(nameof(CreateCharacterRequest.CharacterClassName), "Either CharacterClassName or CharacterClassNumber is required.")])
                .Concat(value.Level is >= 1 and <= short.MaxValue ? [] : [new ApiFieldError(nameof(CreateCharacterRequest.Level), "Level must be between 1 and 32767.")])
                .Concat(value.Resets is >= 0 and <= 1000 ? [] : [new ApiFieldError(nameof(CreateCharacterRequest.Resets), "Resets must be between 0 and 1000.")])
                .Concat(value.LevelUpPoints >= 0 ? [] : [new ApiFieldError(nameof(CreateCharacterRequest.LevelUpPoints), "LevelUpPoints must be zero or greater.")])
                .Concat(string.IsNullOrWhiteSpace(value.CharacterStatus) || value.CharacterStatus.Trim().ToLowerInvariant() is "normal" or "gamemaster"
                    ? []
                    : [new ApiFieldError(nameof(CreateCharacterRequest.CharacterStatus), "CharacterStatus must be 'normal' or 'gameMaster'.")])
                .ToList(),
            CharacterItemRequest value => ValidateTarget(value.TargetCharacter, "TargetCharacter")
                .Concat(value.Storage is "Inventory" or "Vault" or "Auto" ? [] : [new ApiFieldError(nameof(CharacterItemRequest.Storage), "Storage must be 'Inventory', 'Vault', or 'Auto'.")])
                .Concat(value.ItemNumber is >= 0 ? [] : [new ApiFieldError(nameof(CharacterItemRequest.ItemNumber), "ItemNumber must be non-negative.")])
                .Concat(value.Count is >= 1 ? [] : [new ApiFieldError(nameof(CharacterItemRequest.Count), "Count must be at least 1.")])
                .ToList(),
            RemoveCharacterItemRequest value => ValidateTarget(value.TargetCharacter, "TargetCharacter")
                .Concat(value.Storage is "Inventory" or "Vault" ? [] : [new ApiFieldError(nameof(RemoveCharacterItemRequest.Storage), "Storage must be 'Inventory' or 'Vault'.")])
                .Concat(value.ItemId != Guid.Empty ? [] : [new ApiFieldError(nameof(RemoveCharacterItemRequest.ItemId), "ItemId is required.")])
                .ToList(),
            ApplyItemPackRequest value => ValidateTarget(value.TargetCharacter, "TargetCharacter")
                .Concat(value.Storage is "Inventory" or "Vault" or "Auto" ? [] : [new ApiFieldError(nameof(ApplyItemPackRequest.Storage), "Storage must be 'Inventory', 'Vault', or 'Auto'.")])
                .Concat(value.PackId != Guid.Empty ? [] : [new ApiFieldError(nameof(ApplyItemPackRequest.PackId), "PackId is required.")])
                .ToList(),
            SaveItemPackRequest value => (string.IsNullOrWhiteSpace(value.Name) ? [new ApiFieldError(nameof(SaveItemPackRequest.Name), "Name is required.")] : new List<ApiFieldError>())
                .Concat(value.Items.Count > 0 ? [] : [new ApiFieldError(nameof(SaveItemPackRequest.Items), "At least one item is required.")])
                .ToList(),
            DeleteItemPackMutationRequest value => value.PackId == Guid.Empty
                ? [new ApiFieldError(nameof(DeleteItemPackMutationRequest.PackId), "PackId is required.")]
                : [],
            SummonMonsterRequest value => ValidateTarget(value.TargetCharacter, "TargetCharacter")
                .Concat(value.MonsterNumber is >= 0 ? [] : [new ApiFieldError(nameof(SummonMonsterRequest.MonsterNumber), "MonsterNumber must be non-negative.")])
                .Concat(value.Count is >= 1 and <= 20 ? [] : [new ApiFieldError(nameof(SummonMonsterRequest.Count), "Count must be between 1 and 20.")])
                .Concat(value.Radius is >= 0 and <= 10 ? [] : [new ApiFieldError(nameof(SummonMonsterRequest.Radius), "Radius must be between 0 and 10.")])
                .ToList(),
            TeleportRequest value => ValidateTarget(value.TargetCharacter, "TargetCharacter"),
            BroadcastRequest value => string.IsNullOrWhiteSpace(value.Message)
                ? [new ApiFieldError(nameof(BroadcastRequest.Message), "Message is required.")]
                : [],
            DisconnectRequest value => ValidateTarget(value.TargetCharacter, "TargetCharacter"),
            CreateAccountRequest value => ValidateTarget(value.LoginName, nameof(CreateAccountRequest.LoginName))
                .Concat(value.Password?.Length is >= 8 and <= 20 ? [] : [new ApiFieldError(nameof(CreateAccountRequest.Password), "Password must contain between 8 and 20 characters.")])
                .ToList(),
            ChangeAccountStateMutationRequest value => ValidateTarget(value.LoginName, nameof(ChangeAccountStateMutationRequest.LoginName)),
            ChangeAccountPasswordMutationRequest value => ValidateTarget(value.LoginName, nameof(ChangeAccountPasswordMutationRequest.LoginName)),
            UpdateAccountRequest value => ValidateTarget(value.LoginName, nameof(UpdateAccountRequest.LoginName))
                .Concat((string.IsNullOrWhiteSpace(value.Password) == value.Locked.HasValue) ? [new ApiFieldError("Password/Locked", "Specify exactly one of Password or Locked.")] : [])
                .ToList(),
            GiveMoneyRequest value => ValidateTarget(value.TargetCharacter, "TargetCharacter")
                .Concat(string.Equals(value.Mode, "add", StringComparison.OrdinalIgnoreCase) || string.Equals(value.Mode, "set", StringComparison.OrdinalIgnoreCase)
                    ? []
                    : [new ApiFieldError(nameof(GiveMoneyRequest.Mode), "Mode must be either add or set.")])
                .Concat(string.Equals(value.Mode, "add", StringComparison.OrdinalIgnoreCase) && value.Amount == 0
                    ? [new ApiFieldError(nameof(GiveMoneyRequest.Amount), "Amount must be greater than zero when mode is add.")]
                    : [])
                .ToList(),
            ServerActionRequest value => value.ServerId < 0
                ? [new ApiFieldError(nameof(ServerActionRequest.ServerId), "ServerId must be non-negative.")]
                : [],
            ServerCapacityActionRequest value => (value.ServerId < 0 ? [new ApiFieldError(nameof(ServerCapacityActionRequest.ServerId), "ServerId must be non-negative.")] : new List<ApiFieldError>())
                .Concat(value.MaximumPlayers is >= 1 and <= short.MaxValue ? [] : [new ApiFieldError(nameof(ServerCapacityActionRequest.MaximumPlayers), "MaximumPlayers must be between 1 and 32767.")])
                .ToList(),
            EventStartActionRequest value => (Guid.TryParse(value.Key, out _) ? [] : new List<ApiFieldError> { new(nameof(EventStartActionRequest.Key), "Key must be the GUID of an event, as returned by GET /events.") })
                .Concat(value.ServerId is null or >= 0 ? [] : [new ApiFieldError(nameof(EventStartActionRequest.ServerId), "ServerId must be non-negative.")])
                .ToList(),
            RateBoostRequest value => (value.ServerId is null or >= 0 ? [] : new List<ApiFieldError> { new(nameof(RateBoostRequest.ServerId), "ServerId must be non-negative.") })
                .Concat(value.PercentIncrease is >= 1 and <= 2000 ? [] : [new ApiFieldError(nameof(RateBoostRequest.PercentIncrease), "PercentIncrease must be between 1 and 2000.")])
                .Concat(value.DurationHours is >= 0.05 and <= 168 ? [] : [new ApiFieldError(nameof(RateBoostRequest.DurationHours), "DurationHours must be between 0.05 and 168.")])
                .ToList(),
            PlugInEnabledMutationRequest value => Guid.TryParse(value.Key, out _)
                ? []
                : [new ApiFieldError(nameof(PlugInEnabledMutationRequest.Key), "The plugin/event key must be a GUID.")],
            EventScheduleMutationRequest value => (Guid.TryParse(value.Key, out _) ? [] : new List<ApiFieldError> { new(nameof(EventScheduleMutationRequest.Key), "The event key must be a GUID.") })
                .Concat(value.Request.DurationMinutes is null or (>= 1 and <= 1440) ? [] : [new ApiFieldError(nameof(EventScheduleRequest.DurationMinutes), "DurationMinutes must be between 1 and 1440.")])
                .Concat(value.Request.Multiplier is null or (>= 1 and <= 21) ? [] : [new ApiFieldError(nameof(EventScheduleRequest.Multiplier), "Multiplier must be between 1 and 21.")])
                .Concat(value.Request.Times is not { Count: 0 } ? [] : [new ApiFieldError(nameof(EventScheduleRequest.Times), "At least one start time is required.")])
                .ToList(),
            PlugInConfigurationMutationRequest value => (Guid.TryParse(value.TypeId, out _) ? [] : new List<ApiFieldError> { new(nameof(PlugInConfigurationMutationRequest.TypeId), "The plugin id must be a GUID.") })
                .Concat(string.IsNullOrWhiteSpace(value.Configuration) ? [new ApiFieldError(nameof(PlugInConfigurationMutationRequest.Configuration), "The configuration JSON is required.")] : [])
                .ToList(),
            CreateSpawnAreaRequest value => (value.MapNumber >= 0 ? [] : new List<ApiFieldError> { new(nameof(CreateSpawnAreaRequest.MapNumber), "MapNumber must be non-negative.") })
                .Concat(value.MonsterNumber is >= 0 ? [] : [new ApiFieldError(nameof(CreateSpawnAreaRequest.MonsterNumber), "MonsterNumber must be non-negative.")])
                .Concat(value.Quantity is >= 1 and <= 50 ? [] : [new ApiFieldError(nameof(CreateSpawnAreaRequest.Quantity), "Quantity must be between 1 and 50.")])
                .Concat(value.Radius is <= 64 ? [] : [new ApiFieldError(nameof(CreateSpawnAreaRequest.Radius), "Radius must not exceed 64.")])
                .ToList(),
            DeleteSpawnAreaMutationRequest value => value.SpawnAreaId == Guid.Empty
                ? [new ApiFieldError(nameof(DeleteSpawnAreaMutationRequest.SpawnAreaId), "SpawnAreaId is required.")]
                : [],
            MoveSpawnAreaMutationRequest value => (value.SpawnAreaId == Guid.Empty ? [new ApiFieldError(nameof(MoveSpawnAreaMutationRequest.SpawnAreaId), "SpawnAreaId is required.")] : new List<ApiFieldError>())
                .Concat(value.Radius <= 64 ? [] : [new ApiFieldError(nameof(MoveSpawnAreaMutationRequest.Radius), "Radius must not exceed 64.")])
                .ToList(),
            ClearMapMonstersRequest value => (value.ServerId >= 0 ? [] : new List<ApiFieldError> { new(nameof(ClearMapMonstersRequest.ServerId), "ServerId must be non-negative.") })
                .Concat(value.MapNumber is >= 0 ? [] : [new ApiFieldError(nameof(ClearMapMonstersRequest.MapNumber), "MapNumber must be non-negative.")])
                .ToList(),
            RemoveMonsterRequest value => (value.ServerId >= 0 ? [] : new List<ApiFieldError> { new(nameof(RemoveMonsterRequest.ServerId), "ServerId must be non-negative.") })
                .Concat(value.MapNumber is >= 0 ? [] : [new ApiFieldError(nameof(RemoveMonsterRequest.MapNumber), "MapNumber must be non-negative.")])
                .Concat(value.MonsterId is >= 0 and <= ushort.MaxValue ? [] : [new ApiFieldError(nameof(RemoveMonsterRequest.MonsterId), "MonsterId must be a runtime object id.")])
                .ToList(),
            _ => [new ApiFieldError("request", $"Unsupported action '{action}'.")],
        };
    }

    private static List<ApiFieldError> ValidateTarget(string? value, string field)
    {
        return string.IsNullOrWhiteSpace(value)
            ? [new ApiFieldError(field, "Value is required.")]
            : [];
    }

    private static bool IsDryRun<TRequest>(TRequest request)
    {
        return request switch
        {
            DropItemNearPlayerRequest value => value.DryRun,
            CreateCharacterRequest value => value.DryRun,
            CharacterItemRequest value => value.DryRun,
            RemoveCharacterItemRequest value => value.DryRun,
            ApplyItemPackRequest value => value.DryRun,
            SaveItemPackRequest value => value.DryRun,
            DeleteItemPackMutationRequest value => value.DryRun,
            GiveMoneyRequest value => value.DryRun,
            SummonMonsterRequest value => value.DryRun,
            TeleportRequest value => value.DryRun,
            BroadcastRequest value => value.DryRun,
            DisconnectRequest value => value.DryRun,
            CreateAccountRequest value => value.DryRun,
            ChangeAccountStateMutationRequest value => value.DryRun,
            ChangeAccountPasswordMutationRequest value => value.DryRun,
            UpdateAccountRequest value => value.DryRun,
            ServerActionRequest value => value.DryRun,
            ServerCapacityActionRequest value => value.DryRun,
            EventStartActionRequest value => value.DryRun,
            RateBoostRequest value => value.DryRun,
            PlugInEnabledMutationRequest value => value.DryRun,
            EventScheduleMutationRequest value => value.Request.DryRun,
            PlugInConfigurationMutationRequest value => value.DryRun,
            CreateSpawnAreaRequest value => value.DryRun,
            DeleteSpawnAreaMutationRequest value => value.DryRun,
            MoveSpawnAreaMutationRequest value => value.DryRun,
            ClearMapMonstersRequest value => value.DryRun,
            RemoveMonsterRequest value => value.DryRun,
            _ => false,
        };
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        options.Converters.Add(new MUnique.OpenMU.Interfaces.Serialization.CanonicalUnsigned64JsonConverter());
        return options;
    }

    private string ComputePasswordDigest(string password)
    {
        var bytes = Encoding.UTF8.GetBytes(password);
        try
        {
            return this.ComputeKeyedHash("password-fingerprint-v1", bytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    private string ComputeKeyedHash(string purpose, byte[] payload)
    {
        var purposeBytes = Encoding.UTF8.GetBytes($"{purpose}\0");
        var input = new byte[purposeBytes.Length + payload.Length];
        try
        {
            Buffer.BlockCopy(purposeBytes, 0, input, 0, purposeBytes.Length);
            Buffer.BlockCopy(payload, 0, input, purposeBytes.Length, payload.Length);
            return Convert.ToHexString(HMACSHA256.HashData(this._idempotencyHmacKey, input));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(purposeBytes);
            CryptographicOperations.ZeroMemory(input);
        }
    }
}

internal sealed record ServerActionRequest(int ServerId, bool DryRun);
internal sealed record ServerCapacityActionRequest(int ServerId, int MaximumPlayers, bool DryRun);
internal sealed record EventStartActionRequest(string Key, int? ServerId, bool DryRun);
internal sealed record PlugInEnabledMutationRequest(string Key, bool Enabled, bool DryRun);
internal sealed record EventScheduleMutationRequest(string Key, EventScheduleRequest Request);
internal sealed record PlugInConfigurationMutationRequest(string TypeId, string Configuration, bool DryRun);
internal sealed record DeleteSpawnAreaMutationRequest(Guid SpawnAreaId, bool DryRun);
internal sealed record MoveSpawnAreaMutationRequest(Guid SpawnAreaId, byte CenterX, byte CenterY, byte Radius, bool DryRun);
internal sealed record ChangeAccountStateMutationRequest(string LoginName, AccountState State, bool DryRun);
internal sealed record ChangeAccountPasswordMutationRequest(string LoginName, string PasswordDigest, bool DryRun);
internal sealed record DeleteItemPackMutationRequest(Guid PackId, bool DryRun);

/// <summary>
/// Raised on validation errors.
/// </summary>
public sealed class MuControlValidationException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MuControlValidationException"/> class.
    /// </summary>
    public MuControlValidationException(IReadOnlyList<ApiFieldError> errors)
        : base("The request is invalid.")
    {
        this.Errors = errors;
    }

    /// <summary>
    /// Gets the validation errors.
    /// </summary>
    public IReadOnlyList<ApiFieldError> Errors { get; }
}

/// <summary>
/// Raised on idempotency conflicts.
/// </summary>
public sealed class MuControlConflictException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MuControlConflictException"/> class.
    /// </summary>
    public MuControlConflictException(string message)
        : base(message)
    {
    }
}
