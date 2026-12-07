// <copyright file="MuControlEndpointMapper.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using MUnique.OpenMU.MuControl.Models;
using MUnique.OpenMU.MuControl.Options;
using MUnique.OpenMU.MuControl.Requests;
using MUnique.OpenMU.MuControl.Services;
using MUnique.OpenMU.MuControl.Services.Auth;
using MUnique.OpenMU.MuControl.Services.Bridge;

namespace MUnique.OpenMU.MuControl.Endpoints;

/// <summary>
/// Maps MuControl endpoints.
/// </summary>
public sealed class MuControlEndpointMapper
{
    private readonly MuControlRuntimeOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="MuControlEndpointMapper"/> class.
    /// </summary>
    public MuControlEndpointMapper(IOptions<MuControlRuntimeOptions> options)
    {
        this._options = options.Value;
    }

    /// <summary>
    /// Maps the endpoints.
    /// </summary>
    /// <param name="app">The application.</param>
    public void Map(WebApplication app)
    {
        var api = app.MapGroup("/api/v1");

        api.MapGet("/health", async (IMuControlCoordinator coordinator, CancellationToken ct) =>
        {
            var health = await coordinator.GetHealthAsync(ct).ConfigureAwait(false);
            return Results.Ok(health);
        });

        api.MapGet("/meta/capabilities", (IMuControlCoordinator coordinator) => Results.Ok(coordinator.GetCapabilities()));

        api.MapPost("/session/local", (HttpContext context, ILocalUiSessionService localSession) =>
        {
            if (!localSession.IsEnabled)
            {
                return Results.NotFound();
            }

            if (!localSession.CanIssueSession(context))
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }

            localSession.IssueSession(context);
            return Results.Ok(new { authenticated = true, mode = "local-session" });
        });

        api.MapGet("/servers", async (IMuControlCoordinator coordinator, CancellationToken ct) =>
            await ToQueryResultAsync(await coordinator.GetServersAsync(ct).ConfigureAwait(false), "servers").ConfigureAwait(false));

        api.MapGet("/players/online", async (IMuControlCoordinator coordinator, CancellationToken ct) =>
            await ToQueryResultAsync(await coordinator.GetOnlinePlayersAsync(ct).ConfigureAwait(false), "players").ConfigureAwait(false));

        api.MapGet("/catalog/items", async (IMuControlCoordinator coordinator, string? query, int? limit, CancellationToken ct) =>
            await ToQueryResultAsync(await coordinator.GetItemsAsync(query, limit ?? 20, ct).ConfigureAwait(false), "items").ConfigureAwait(false));

        api.MapGet("/catalog/monsters", async (IMuControlCoordinator coordinator, string? query, int? limit, CancellationToken ct) =>
            await ToQueryResultAsync(await coordinator.GetMonstersAsync(query, limit ?? 20, ct).ConfigureAwait(false), "monsters").ConfigureAwait(false));

        api.MapGet("/maps", async (IMuControlCoordinator coordinator, CancellationToken ct) =>
            await ToQueryResultAsync(await coordinator.GetMapsAsync(ct).ConfigureAwait(false), "maps").ConfigureAwait(false));

        api.MapGet("/maps/{serverId:int}/{mapNumber:int}/terrain", async (IMuControlCoordinator coordinator, int serverId, short mapNumber, int? discriminator, CancellationToken ct) =>
            await ToQueryResultAsync(await coordinator.GetMapTerrainAsync(serverId, mapNumber, discriminator, ct).ConfigureAwait(false), "map terrain").ConfigureAwait(false));

        api.MapGet("/maps/{serverId:int}/{mapNumber:int}/objects", async (IMuControlCoordinator coordinator, int serverId, short mapNumber, int? discriminator, CancellationToken ct) =>
            await ToQueryResultAsync(await coordinator.GetMapObjectsAsync(serverId, mapNumber, discriminator, ct).ConfigureAwait(false), "map objects").ConfigureAwait(false));

        api.MapGet("/maps/{mapNumber:int}/spawn-areas", async (IMuControlCoordinator coordinator, short mapNumber, int? discriminator, CancellationToken ct) =>
            await ToQueryResultAsync(await coordinator.GetMapSpawnAreasAsync(mapNumber, discriminator, ct).ConfigureAwait(false), "map spawn areas").ConfigureAwait(false));

        api.MapPost("/maps/spawn-areas", async (HttpContext context, IMuControlCoordinator coordinator, CreateSpawnAreaRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "create-spawn-area", request, (service, idempotencyKey, reason, token) => service.CreateSpawnAreaAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/maps/remove-monster", async (HttpContext context, IMuControlCoordinator coordinator, RemoveMonsterRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "remove-monster", request, (service, idempotencyKey, reason, token) => service.RemoveMonsterAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/maps/clear-monsters", async (HttpContext context, IMuControlCoordinator coordinator, ClearMapMonstersRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "clear-map-monsters", request, (service, idempotencyKey, reason, token) => service.ClearMapMonstersAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/maps/spawn-areas/{spawnAreaId:guid}/delete", async (HttpContext context, IMuControlCoordinator coordinator, Guid spawnAreaId, DeleteSpawnAreaRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "delete-spawn-area", request, (service, idempotencyKey, reason, token) => service.DeleteSpawnAreaAsync(spawnAreaId, request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/maps/spawn-areas/{spawnAreaId:guid}/move", async (HttpContext context, IMuControlCoordinator coordinator, Guid spawnAreaId, MoveSpawnAreaRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "move-spawn-area", request, (service, idempotencyKey, reason, token) => service.MoveSpawnAreaAsync(spawnAreaId, request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapGet("/accounts", async (HttpContext context, IMuControlCoordinator coordinator, string? query, int? offset, int? limit, CancellationToken ct) =>
        {
            var authError = ValidateReadAccess(context);
            if (authError is not null)
            {
                return authError;
            }

            return await ToRawQueryResultAsync(await coordinator.GetAccountsAsync(query, offset ?? 0, limit ?? 20, ct).ConfigureAwait(false), "accounts").ConfigureAwait(false);
        });

        api.MapGet("/logs", async (HttpContext context, IMuControlCoordinator coordinator, int limit, string? level, string? query, CancellationToken ct) =>
        {
            var authError = ValidateReadAccess(context);
            if (authError is not null)
            {
                return authError;
            }

            return await ToRawQueryResultAsync(await coordinator.GetLogsAsync(limit <= 0 ? 100 : limit, level, query, ct).ConfigureAwait(false), "logs").ConfigureAwait(false);
        });

        api.MapGet("/logs/tail", async (HttpContext context, IMuControlCoordinator coordinator, int limit, string? level, string? query, CancellationToken ct) =>
        {
            var authError = ValidateReadAccess(context);
            if (authError is not null)
            {
                return authError;
            }

            return await ToRawQueryResultAsync(await coordinator.GetLogsAsync(limit <= 0 ? 100 : limit, level, query, ct).ConfigureAwait(false), "logs").ConfigureAwait(false);
        });

        api.MapGet("/audit", async (HttpContext context, IMuControlCoordinator coordinator, int limit, string? idempotencyKey, CancellationToken ct) =>
        {
            var authError = ValidateReadAccess(context);
            if (authError is not null)
            {
                return authError;
            }

            var audit = await coordinator.GetAuditAsync(limit <= 0 ? 100 : limit, idempotencyKey, ct).ConfigureAwait(false);
            return Results.Ok(audit);
        });

        api.MapPost("/accounts", async (HttpContext context, IMuControlCoordinator coordinator, CreateAccountRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "create-account", request, (service, idempotencyKey, reason, token) => service.CreateAccountAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/accounts/create", async (HttpContext context, IMuControlCoordinator coordinator, CreateAccountRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "create-account", request, (service, idempotencyKey, reason, token) => service.CreateAccountAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/accounts/{loginName}/state", async (HttpContext context, IMuControlCoordinator coordinator, string loginName, ChangeAccountStateRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "change-account-state", request, (service, idempotencyKey, reason, token) => service.ChangeAccountStateAsync(loginName, request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/accounts/{loginName}/password", async (HttpContext context, IMuControlCoordinator coordinator, string loginName, ChangeAccountPasswordRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "change-account-password", request, (service, idempotencyKey, reason, token) => service.ChangeAccountPasswordAsync(loginName, request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/accounts/update", async (HttpContext context, IMuControlCoordinator coordinator, UpdateAccountRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "update-account", request, (service, idempotencyKey, reason, token) => service.UpdateAccountAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/actions/drop-item-near-player", async (HttpContext context, IMuControlCoordinator coordinator, DropItemNearPlayerRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "drop-item-near-player", request, (service, idempotencyKey, reason, token) => service.DropItemNearPlayerAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapGet("/characters/{characterName}/storage/{storage}", async (HttpContext context, IMuControlCoordinator coordinator, string characterName, string storage, CancellationToken ct) =>
        {
            var authError = ValidateReadAccess(context);
            if (authError is not null)
            {
                return authError;
            }

            return await ToRawQueryResultAsync(await coordinator.GetCharacterStorageAsync(characterName, storage, ct).ConfigureAwait(false), "character storage").ConfigureAwait(false);
        });

        api.MapPost("/actions/create-character", async (HttpContext context, IMuControlCoordinator coordinator, CreateCharacterRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "create-character", request, (service, idempotencyKey, reason, token) => service.CreateCharacterAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/actions/add-character-item", async (HttpContext context, IMuControlCoordinator coordinator, CharacterItemRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "add-character-item", request, (service, idempotencyKey, reason, token) => service.AddCharacterItemAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/actions/remove-character-item", async (HttpContext context, IMuControlCoordinator coordinator, RemoveCharacterItemRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "remove-character-item", request, (service, idempotencyKey, reason, token) => service.RemoveCharacterItemAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapGet("/item-packs", async (HttpContext context, IMuControlCoordinator coordinator, CancellationToken ct) =>
        {
            var authError = ValidateReadAccess(context);
            if (authError is not null)
            {
                return authError;
            }

            return Results.Ok(await coordinator.GetItemPacksAsync(ct).ConfigureAwait(false));
        });

        api.MapPost("/item-packs", async (HttpContext context, IMuControlCoordinator coordinator, SaveItemPackRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "save-item-pack", request, (service, idempotencyKey, reason, token) => service.SaveItemPackAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/item-packs/{packId:guid}/delete", async (HttpContext context, IMuControlCoordinator coordinator, Guid packId, DeleteItemPackRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "delete-item-pack", request, (service, idempotencyKey, reason, token) => service.DeleteItemPackAsync(packId, request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/actions/apply-item-pack", async (HttpContext context, IMuControlCoordinator coordinator, ApplyItemPackRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "apply-item-pack", request, (service, idempotencyKey, reason, token) => service.ApplyItemPackAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/actions/give-money", async (HttpContext context, IMuControlCoordinator coordinator, GiveMoneyRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "give-money", request, (service, idempotencyKey, reason, token) => service.GiveMoneyAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/actions/summon-monster", async (HttpContext context, IMuControlCoordinator coordinator, SummonMonsterRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "summon-monster", request, (service, idempotencyKey, reason, token) => service.SummonMonsterAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/actions/teleport", async (HttpContext context, IMuControlCoordinator coordinator, TeleportRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "teleport", request, (service, idempotencyKey, reason, token) => service.TeleportAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/actions/broadcast", async (HttpContext context, IMuControlCoordinator coordinator, BroadcastRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "broadcast", request, (service, idempotencyKey, reason, token) => service.BroadcastAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/actions/disconnect", async (HttpContext context, IMuControlCoordinator coordinator, DisconnectRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "disconnect", request, (service, idempotencyKey, reason, token) => service.DisconnectAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/servers/{serverId:int}/start", async (HttpContext context, IMuControlCoordinator coordinator, int serverId, bool dryRun = false, CancellationToken ct = default) =>
            await ExecuteMutationAsync(context, coordinator, "start-server", new { serverId, dryRun }, (service, idempotencyKey, reason, token) => service.StartServerAsync(serverId, dryRun, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/servers/{serverId:int}/stop", async (HttpContext context, IMuControlCoordinator coordinator, int serverId, bool dryRun = false, CancellationToken ct = default) =>
            await ExecuteMutationAsync(context, coordinator, "stop-server", new { serverId, dryRun }, (service, idempotencyKey, reason, token) => service.StopServerAsync(serverId, dryRun, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/servers/{serverId:int}/restart", async (HttpContext context, IMuControlCoordinator coordinator, int serverId, bool dryRun = false, CancellationToken ct = default) =>
            await ExecuteMutationAsync(context, coordinator, "restart-server", new { serverId, dryRun }, (service, idempotencyKey, reason, token) => service.RestartServerAsync(serverId, dryRun, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/servers/{serverId:int}/capacity", async (HttpContext context, IMuControlCoordinator coordinator, int serverId, ServerCapacityRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "set-server-capacity", request, (service, idempotencyKey, reason, token) => service.SetServerCapacityAsync(serverId, request.MaximumPlayers, request.DryRun, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapGet("/events", async (IMuControlCoordinator coordinator, CancellationToken ct) =>
            await ToQueryResultAsync(await coordinator.GetEventsAsync(ct).ConfigureAwait(false), "events").ConfigureAwait(false));

        api.MapPost("/events/{key}/start", async (HttpContext context, IMuControlCoordinator coordinator, string key, EventStartRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "start-event", request, (service, idempotencyKey, reason, token) => service.StartEventAsync(key, request.ServerId, request.DryRun, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/events/experience-boost/start", async (HttpContext context, IMuControlCoordinator coordinator, RateBoostRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "start-experience-boost", request, (service, idempotencyKey, reason, token) => service.StartExperienceBoostAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/events/drop-rate-boost/start", async (HttpContext context, IMuControlCoordinator coordinator, RateBoostRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "start-drop-rate-boost", request, (service, idempotencyKey, reason, token) => service.StartDropRateBoostAsync(request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/events/{key}/enabled", async (HttpContext context, IMuControlCoordinator coordinator, string key, PlugInEnabledRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "set-event-enabled", request, (service, idempotencyKey, reason, token) => service.SetEventEnabledAsync(key, request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/events/{key}/schedule", async (HttpContext context, IMuControlCoordinator coordinator, string key, EventScheduleRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "set-event-schedule", request, (service, idempotencyKey, reason, token) => service.SetEventScheduleAsync(key, request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapGet("/plugins", async (IMuControlCoordinator coordinator, CancellationToken ct) =>
            await ToQueryResultAsync(await coordinator.GetPlugInsAsync(ct).ConfigureAwait(false), "plugins").ConfigureAwait(false));

        api.MapGet("/plugins/{typeId}/configuration", async (IMuControlCoordinator coordinator, string typeId, CancellationToken ct) =>
            await ToQueryResultAsync(await coordinator.GetPlugInConfigurationAsync(typeId, ct).ConfigureAwait(false), "plugin configuration").ConfigureAwait(false));

        api.MapPost("/plugins/{typeId}/enabled", async (HttpContext context, IMuControlCoordinator coordinator, string typeId, PlugInEnabledRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "set-plugin-enabled", request, (service, idempotencyKey, reason, token) => service.SetPlugInEnabledAsync(typeId, request, idempotencyKey, reason, token), ct).ConfigureAwait(false));

        api.MapPost("/plugins/{typeId}/configuration", async (HttpContext context, IMuControlCoordinator coordinator, string typeId, PlugInConfigurationRequest request, CancellationToken ct) =>
            await ExecuteMutationAsync(context, coordinator, "set-plugin-configuration", request, (service, idempotencyKey, reason, token) => service.SetPlugInConfigurationAsync(typeId, request, idempotencyKey, reason, token), ct).ConfigureAwait(false));
    }

    private static async ValueTask<IResult> ExecuteMutationAsync<TRequest>(
        HttpContext context,
        IMuControlCoordinator coordinator,
        string action,
        TRequest request,
        Func<IMuControlCoordinator, string, string, CancellationToken, ValueTask<ActionExecutionOutcome>> execute,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateMutationRequest(context, request);
        if (validationError is not null)
        {
            return validationError;
        }

        var idempotencyKey = context.Request.Headers["Idempotency-Key"].ToString().Trim();
        var reason = context.Request.Headers["X-MuControl-Reason"].ToString().Trim();

        try
        {
            var result = await execute(coordinator, idempotencyKey, reason, cancellationToken).ConfigureAwait(false);
            return Results.Json(result.Payload, statusCode: result.StatusCode);
        }
        catch (MuControlValidationException ex)
        {
            return Results.BadRequest(new ApiErrorResponse("validation_error", ex.Message, ex.Errors, context.TraceIdentifier));
        }
        catch (MuControlConflictException ex)
        {
            return Results.Conflict(new ApiErrorResponse("idempotency_conflict", ex.Message, null, context.TraceIdentifier));
        }
    }

    private static IResult? ValidateMutationRequest<TRequest>(HttpContext context, TRequest request)
    {
        var options = context.RequestServices.GetRequiredService<IOptions<MuControlRuntimeOptions>>().Value;
        var authorizationHeader = context.Request.Headers.Authorization.ToString();

        if (string.IsNullOrWhiteSpace(options.OperatorToken))
        {
            return Results.Problem("Operator token is not configured.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        if (!TryValidateBearerToken(authorizationHeader, options.OperatorToken)
            && !IsLocalSessionAuthorized(context))
        {
            return Results.Unauthorized();
        }

        if (!Guid.TryParse(context.Request.Headers["Idempotency-Key"].ToString().Trim(), out _))
        {
            return Results.BadRequest(new ApiErrorResponse("invalid_header", "Idempotency-Key must be a UUID.", [new ApiFieldError("Idempotency-Key", "A UUID value is required.")], context.TraceIdentifier));
        }

        if (!TryGetReason(context.Request.Headers["X-MuControl-Reason"].ToString(), out _))
        {
            return Results.BadRequest(new ApiErrorResponse("invalid_header", "X-MuControl-Reason must be 3-200 characters.", [new ApiFieldError("X-MuControl-Reason", "A 3-200 character reason is required.")], context.TraceIdentifier));
        }

        return null;
    }

    private IResult? ValidateReadAccess(HttpContext context)
    {
        var options = context.RequestServices.GetRequiredService<IOptions<MuControlRuntimeOptions>>().Value;
        var authorizationHeader = context.Request.Headers.Authorization.ToString();

        if (string.IsNullOrWhiteSpace(options.OperatorToken))
        {
            return Results.Problem("Operator token is not configured.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        if (!TryValidateBearerToken(authorizationHeader, options.OperatorToken)
            && !IsLocalSessionAuthorized(context))
        {
            return Results.Unauthorized();
        }

        return null;
    }

    private static ValueTask<IResult> ToQueryResultAsync<T>(BridgeCallResult<T> result, string capability)
    {
        if (result.Success)
        {
            return ValueTask.FromResult<IResult>(Results.Ok(result.Value));
        }

        return ValueTask.FromResult<IResult>(Results.Json(
            new ApiErrorResponse(result.Error?.Code ?? "bridge_error", result.Error?.Message ?? $"The {capability} capability failed.", null),
            statusCode: result.StatusCode));
    }

    private static ValueTask<IResult> ToRawQueryResultAsync(BridgeCallResult<JsonNode?> result, string capability)
    {
        if (result.Success)
        {
            return ValueTask.FromResult<IResult>(Results.Json(result.Value));
        }

        return ValueTask.FromResult<IResult>(Results.Json(
            new ApiErrorResponse(result.Error?.Code ?? "bridge_error", result.Error?.Message ?? $"The {capability} capability failed.", null),
            statusCode: result.StatusCode));
    }

    private static bool TryValidateBearerToken(string? providedToken, string expectedToken)
    {
        if (string.IsNullOrWhiteSpace(providedToken))
        {
            return false;
        }

        const string Prefix = "Bearer ";
        if (!providedToken.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var tokenValue = providedToken[Prefix.Length..].Trim();
        if (tokenValue.Length != expectedToken.Length)
        {
            return false;
        }

        var expectedBytes = Encoding.UTF8.GetBytes(expectedToken);
        var providedBytes = Encoding.UTF8.GetBytes(tokenValue);
        return CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }

    private static bool IsLocalSessionAuthorized(HttpContext context)
    {
        return context.RequestServices
            .GetService<ILocalUiSessionService>()?
            .IsSessionAuthorized(context) == true;
    }

    private static bool TryGetReason(string value, out string reason)
    {
        reason = value.Trim();
        return reason.Length is >= 3 and <= 200;
    }
}

/// <summary>
/// Endpoint mapping extension.
/// </summary>
public static class MuControlEndpointMapperExtensions
{
    /// <summary>
    /// Maps MuControl endpoints.
    /// </summary>
    /// <param name="app">The application.</param>
    public static void MapMuControlEndpoints(this WebApplication app)
    {
        app.Services.GetRequiredService<MuControlEndpointMapper>().Map(app);
    }
}
