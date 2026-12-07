// <copyright file="MuControlBridgeClient.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.MuControl.Models;
using MUnique.OpenMU.MuControl.Options;
using MUnique.OpenMU.MuControl.Requests;

namespace MUnique.OpenMU.MuControl.Services.Bridge;

/// <summary>
/// HTTP bridge client.
/// </summary>
public sealed class MuControlBridgeClient : IMuControlBridgeClient
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    private readonly HttpClient _httpClient;
    private readonly MuControlRuntimeOptions _options;
    private readonly ILogger<MuControlBridgeClient> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MuControlBridgeClient"/> class.
    /// </summary>
    public MuControlBridgeClient(HttpClient httpClient, IOptions<MuControlRuntimeOptions> options, ILogger<MuControlBridgeClient> logger)
    {
        this._httpClient = httpClient;
        this._options = options.Value;
        this._logger = logger;
        this._httpClient.BaseAddress = this._options.RuntimeUri;
        this._httpClient.Timeout = TimeSpan.FromSeconds(10);

        if (!string.IsNullOrWhiteSpace(this._options.ManagementToken))
        {
            this._httpClient.DefaultRequestHeaders.TryAddWithoutValidation(ManagementBridgeConstants.TokenHeaderName, this._options.ManagementToken);
        }
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<RuntimeManagementHealthResponse>> GetRuntimeHealthAsync(CancellationToken cancellationToken = default)
    {
        return this.GetAsync<RuntimeManagementHealthResponse>($"{ManagementBridgeConstants.RoutePrefix}/health", cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<ManagementServerResponse>>> GetServersAsync(CancellationToken cancellationToken = default)
    {
        return this.GetAsync<IReadOnlyList<ManagementServerResponse>>($"{ManagementBridgeConstants.RoutePrefix}/servers", cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<OnlinePlayerResponse>>> GetOnlinePlayersAsync(CancellationToken cancellationToken = default)
    {
        return this.GetAsync<IReadOnlyList<OnlinePlayerResponse>>($"{ManagementBridgeConstants.RoutePrefix}/players/online", cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<ItemCatalogEntryResponse>>> GetItemsAsync(string? query, int limit, CancellationToken cancellationToken = default)
    {
        return this.GetAsync<IReadOnlyList<ItemCatalogEntryResponse>>(this.BuildQueryUri($"{ManagementBridgeConstants.RoutePrefix}/catalog/items", query, null, limit), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<MonsterCatalogEntryResponse>>> GetMonstersAsync(string? query, int limit, CancellationToken cancellationToken = default)
    {
        return this.GetAsync<IReadOnlyList<MonsterCatalogEntryResponse>>(this.BuildQueryUri($"{ManagementBridgeConstants.RoutePrefix}/catalog/monsters", query, null, limit), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<MapSummaryResponse>>> GetMapsAsync(CancellationToken cancellationToken = default)
    {
        return this.GetAsync<IReadOnlyList<MapSummaryResponse>>($"{ManagementBridgeConstants.RoutePrefix}/maps", cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<MapTerrainResponse>> GetMapTerrainAsync(int serverId, short mapNumber, int? discriminator, CancellationToken cancellationToken = default)
    {
        return this.GetAsync<MapTerrainResponse>(
            AppendDiscriminator($"{ManagementBridgeConstants.RoutePrefix}/maps/{serverId}/{mapNumber}/terrain", discriminator),
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<MapObjectsResponse>> GetMapObjectsAsync(int serverId, short mapNumber, int? discriminator, CancellationToken cancellationToken = default)
    {
        return this.GetAsync<MapObjectsResponse>(
            AppendDiscriminator($"{ManagementBridgeConstants.RoutePrefix}/maps/{serverId}/{mapNumber}/objects", discriminator),
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<MapSpawnAreaResponse>>> GetMapSpawnAreasAsync(short mapNumber, int? discriminator, CancellationToken cancellationToken = default)
    {
        return this.GetAsync<IReadOnlyList<MapSpawnAreaResponse>>(
            AppendDiscriminator($"{ManagementBridgeConstants.RoutePrefix}/maps/{mapNumber}/spawn-areas", discriminator),
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> CreateSpawnAreaAsync(CreateSpawnAreaRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<CreateSpawnAreaRequest, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/maps/spawn-areas", request, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> DeleteSpawnAreaAsync(Guid spawnAreaId, DeleteSpawnAreaRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<DeleteSpawnAreaRequest, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/maps/spawn-areas/{spawnAreaId}/delete", request, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> MoveSpawnAreaAsync(Guid spawnAreaId, MoveSpawnAreaRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<MoveSpawnAreaRequest, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/maps/spawn-areas/{spawnAreaId}/move", request, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> ClearMapMonstersAsync(ClearMapMonstersRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<ClearMapMonstersRequest, JsonNode?>(
            AppendDiscriminator($"{ManagementBridgeConstants.RoutePrefix}/maps/{request.ServerId}/{request.MapNumber}/clear-monsters", request.Discriminator),
            request,
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> RemoveMonsterAsync(RemoveMonsterRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<RemoveMonsterRequest, JsonNode?>(
            AppendDiscriminator($"{ManagementBridgeConstants.RoutePrefix}/maps/{request.ServerId}/{request.MapNumber}/remove-monster", request.Discriminator),
            request,
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> GetAccountsAsync(string? query, int offset, int limit, CancellationToken cancellationToken = default)
    {
        return this.GetAsync<JsonNode?>(this.BuildQueryUri($"{ManagementBridgeConstants.RoutePrefix}/accounts", query, offset, limit), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> GetLogsAsync(int limit, string? level, string? query, CancellationToken cancellationToken = default)
    {
        return this.GetAsync<JsonNode?>(this.BuildLogsQueryUri($"{ManagementBridgeConstants.RoutePrefix}/logs", limit, level, query), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> DropItemNearPlayerAsync(DropItemNearPlayerRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<DropItemNearPlayerRequest, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/actions/drop-item-near-player", request, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> GetCharacterStorageAsync(string characterName, string storage, CancellationToken cancellationToken = default)
    {
        return this.GetAsync<JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/characters/{Uri.EscapeDataString(characterName)}/storage/{Uri.EscapeDataString(storage)}", cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> CreateCharacterAsync(CreateCharacterRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<CreateCharacterRequest, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/actions/create-character", request, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> AddCharacterItemAsync(CharacterItemRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<CharacterItemRequest, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/actions/add-character-item", request, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> RemoveCharacterItemAsync(RemoveCharacterItemRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<RemoveCharacterItemRequest, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/actions/remove-character-item", request, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> GiveMoneyAsync(GiveMoneyRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<GiveMoneyRequest, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/actions/give-money", request, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> SummonMonsterAsync(SummonMonsterRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<SummonMonsterRequest, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/actions/summon-monster", request, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> TeleportAsync(TeleportRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<TeleportRequest, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/actions/teleport", request, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> BroadcastAsync(BroadcastRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<BroadcastRequest, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/actions/broadcast", request, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> DisconnectAsync(DisconnectRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<DisconnectRequest, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/actions/disconnect", request, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> CreateAccountAsync(CreateAccountRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<CreateAccountRequest, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/accounts", request, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> ChangeAccountStateAsync(string loginName, ChangeAccountStateRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<ChangeAccountStateRequest, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/accounts/{Uri.EscapeDataString(loginName)}/state", request, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> ChangeAccountPasswordAsync(string loginName, ChangeAccountPasswordRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<ChangeAccountPasswordRequest, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/accounts/{Uri.EscapeDataString(loginName)}/password", request, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> UpdateAccountAsync(UpdateAccountRequest request, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(request.Password) && request.Locked is null)
        {
            return this.ChangeAccountPasswordAsync(request.LoginName, new ChangeAccountPasswordRequest
            {
                Password = request.Password,
                DryRun = request.DryRun,
            }, cancellationToken);
        }

        if (request.Locked.HasValue && string.IsNullOrWhiteSpace(request.Password))
        {
            return this.ChangeAccountStateAsync(request.LoginName, new ChangeAccountStateRequest
            {
                State = request.Locked.Value ? AccountState.Banned : AccountState.Normal,
                DryRun = request.DryRun,
            }, cancellationToken);
        }

        throw new ArgumentException("UpdateAccountRequest must specify exactly one of Password or Locked.");
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> StartServerAsync(int serverId, bool dryRun, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<object, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/servers/{serverId}/start?dryRun={dryRun.ToString().ToLowerInvariant()}", new { }, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> StopServerAsync(int serverId, bool dryRun, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<object, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/servers/{serverId}/stop?dryRun={dryRun.ToString().ToLowerInvariant()}", new { }, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> RestartServerAsync(int serverId, bool dryRun, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<object, JsonNode?>($"{ManagementBridgeConstants.RoutePrefix}/servers/{serverId}/restart?dryRun={dryRun.ToString().ToLowerInvariant()}", new { }, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> SetServerCapacityAsync(int serverId, int maximumPlayers, bool dryRun, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<object, JsonNode?>(
            $"{ManagementBridgeConstants.RoutePrefix}/servers/{serverId}/capacity",
            new { maximumPlayers, dryRun },
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<EventResponse>>> GetEventsAsync(CancellationToken cancellationToken = default)
    {
        return this.GetAsync<IReadOnlyList<EventResponse>>($"{ManagementBridgeConstants.RoutePrefix}/events", cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> StartEventAsync(string key, int? serverId, bool dryRun, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<object, JsonNode?>(
            $"{ManagementBridgeConstants.RoutePrefix}/events/{Uri.EscapeDataString(key)}/start",
            new { serverId, dryRun },
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> StartExperienceBoostAsync(RateBoostRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<object, JsonNode?>(
            $"{ManagementBridgeConstants.RoutePrefix}/events/experience-boost/start",
            new { request.ServerId, request.PercentIncrease, request.DurationHours, request.EventName, request.DryRun },
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> StartDropRateBoostAsync(RateBoostRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<object, JsonNode?>(
            $"{ManagementBridgeConstants.RoutePrefix}/events/drop-rate-boost/start",
            new { request.ServerId, request.PercentIncrease, request.DurationHours, request.EventName, request.DryRun },
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> SetEventEnabledAsync(string key, PlugInEnabledRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<object, JsonNode?>(
            $"{ManagementBridgeConstants.RoutePrefix}/events/{Uri.EscapeDataString(key)}/enabled",
            new { request.Enabled, request.DryRun },
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> SetEventScheduleAsync(string key, EventScheduleRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<object, JsonNode?>(
            $"{ManagementBridgeConstants.RoutePrefix}/events/{Uri.EscapeDataString(key)}/schedule",
            new { request.Times, request.DaysOfWeek, request.DurationMinutes, request.StartMessage, request.EndMessage, request.Multiplier, request.DryRun },
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<IReadOnlyList<PlugInResponse>>> GetPlugInsAsync(CancellationToken cancellationToken = default)
    {
        return this.GetAsync<IReadOnlyList<PlugInResponse>>($"{ManagementBridgeConstants.RoutePrefix}/plugins", cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<PlugInConfigurationResponse>> GetPlugInConfigurationAsync(string typeId, CancellationToken cancellationToken = default)
    {
        return this.GetAsync<PlugInConfigurationResponse>($"{ManagementBridgeConstants.RoutePrefix}/plugins/{Uri.EscapeDataString(typeId)}/configuration", cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> SetPlugInEnabledAsync(string typeId, PlugInEnabledRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<object, JsonNode?>(
            $"{ManagementBridgeConstants.RoutePrefix}/plugins/{Uri.EscapeDataString(typeId)}/enabled",
            new { request.Enabled, request.DryRun },
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<BridgeCallResult<JsonNode?>> SetPlugInConfigurationAsync(string typeId, PlugInConfigurationRequest request, CancellationToken cancellationToken = default)
    {
        return this.PostAsync<object, JsonNode?>(
            $"{ManagementBridgeConstants.RoutePrefix}/plugins/{Uri.EscapeDataString(typeId)}/configuration",
            new { request.Configuration, request.DryRun },
            cancellationToken);
    }

    private async ValueTask<BridgeCallResult<T>> GetAsync<T>(string requestUri, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await this._httpClient.GetAsync(requestUri, cancellationToken).ConfigureAwait(false);
            return await this.ReadResponseAsync<T>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            this._logger.LogWarning(ex, "Bridge GET failed for {RequestUri}.", requestUri);
            return new BridgeCallResult<T>(false, StatusCodes.Status503ServiceUnavailable, default, new ManagementErrorResponse("bridge_unavailable", "The runtime bridge is unavailable."));
        }
    }

    private async ValueTask<BridgeCallResult<TResponse>> PostAsync<TRequest, TResponse>(string requestUri, TRequest request, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await this._httpClient.PostAsJsonAsync(requestUri, request, JsonOptions, cancellationToken).ConfigureAwait(false);
            return await this.ReadResponseAsync<TResponse>(response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            this._logger.LogWarning(ex, "Bridge POST failed for {RequestUri}.", requestUri);
            return new BridgeCallResult<TResponse>(
                false,
                StatusCodes.Status503ServiceUnavailable,
                default,
                new ManagementErrorResponse("outcome_unknown", "The runtime response was lost; the action may have been applied."));
        }
    }

    private async ValueTask<BridgeCallResult<T>> ReadResponseAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var statusCode = (int)response.StatusCode;
        var rawBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (response.IsSuccessStatusCode)
        {
            if (typeof(T) == typeof(JsonNode))
            {
                var node = string.IsNullOrWhiteSpace(rawBody) ? null : JsonNode.Parse(rawBody);
                return new BridgeCallResult<T>(true, statusCode, (T?)(object?)node);
            }

            if (typeof(T) == typeof(string))
            {
                return new BridgeCallResult<T>(true, statusCode, (T?)(object?)rawBody);
            }

            if (string.IsNullOrWhiteSpace(rawBody))
            {
                return new BridgeCallResult<T>(true, statusCode, default);
            }

            var value = JsonSerializer.Deserialize<T>(rawBody, JsonOptions);
            return new BridgeCallResult<T>(true, statusCode, value);
        }

        ManagementErrorResponse? error = null;
        if (!string.IsNullOrWhiteSpace(rawBody))
        {
            try
            {
                error = JsonSerializer.Deserialize<ManagementErrorResponse>(rawBody, JsonOptions);
            }
            catch (JsonException)
            {
                error = new ManagementErrorResponse("bridge_error", rawBody);
            }
        }

        error ??= new ManagementErrorResponse("bridge_error", response.ReasonPhrase ?? "The bridge rejected the request.");
        return new BridgeCallResult<T>(false, statusCode, default, error);
    }

    private static string AppendDiscriminator(string requestUri, int? discriminator)
    {
        return discriminator.HasValue ? $"{requestUri}?discriminator={discriminator.Value}" : requestUri;
    }

    private string BuildQueryUri(string requestUri, string? query, int? offset, int? limit)
    {
        var parameters = new List<string>();
        if (!string.IsNullOrWhiteSpace(query))
        {
            parameters.Add($"query={WebUtility.UrlEncode(query)}");
        }

        if (offset.HasValue)
        {
            parameters.Add($"offset={offset.Value}");
        }

        if (limit.HasValue)
        {
            parameters.Add($"limit={limit.Value}");
        }

        return parameters.Count == 0 ? requestUri : $"{requestUri}?{string.Join('&', parameters)}";
    }

    private string BuildLogsQueryUri(string requestUri, int limit, string? level, string? query)
    {
        var parameters = new List<string>
        {
            $"limit={limit}",
        };

        if (!string.IsNullOrWhiteSpace(level))
        {
            parameters.Add($"level={WebUtility.UrlEncode(level)}");
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            parameters.Add($"query={WebUtility.UrlEncode(query)}");
        }

        return $"{requestUri}?{string.Join('&', parameters)}";
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        // OpenMU's internal bridge currently emits ServerState as its numeric enum value.
        // Keep accepting that representation while also supporting the string form used by
        // MuControl's public API.
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: true));
        options.Converters.Add(new MUnique.OpenMU.Interfaces.Serialization.CanonicalUnsigned64JsonConverter());
        return options;
    }
}
