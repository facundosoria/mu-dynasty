// <copyright file="ServerStatusProbe.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Launch;

using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Sources;

/// <summary>
/// Asks the web for the state of the server, <c>{ "status": "online|maintenance|offline", "playersOnline": n }</c>,
/// and connects to the game server when the web gives no answer.
/// </summary>
internal sealed partial class ServerStatusProbe : IServerStatusProbe
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(2);
    private static readonly ServerStatus Unknown = new(ServerAvailability.Unknown, null);

    private readonly GuardedHttp _http;
    private readonly LauncherCoreOptions _options;
    private readonly ILogger<ServerStatusProbe> _logger;
    private readonly TimeSpan _timeout;

    /// <summary>Initializes a new instance of the <see cref="ServerStatusProbe"/> class.</summary>
    /// <param name="httpClient">A client which does not follow redirections by itself.</param>
    /// <param name="options">The options.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="timeout">The time of each of the two attempts.</param>
    public ServerStatusProbe(
        HttpClient httpClient,
        LauncherCoreOptions options,
        ILogger<ServerStatusProbe> logger,
        TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        this._http = new GuardedHttp(httpClient, options.Endpoints);
        this._options = options;
        this._logger = logger;
        this._timeout = timeout ?? DefaultTimeout;
    }

    /// <inheritdoc />
    public async ValueTask<ServerStatus> GetAsync(ServerEndpoint server, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(server);
        return await this.AskWebAsync(cancellationToken).ConfigureAwait(false)
            ?? await this.ConnectAsync(server, cancellationToken).ConfigureAwait(false);
    }

    private static ServerStatus? Parse(ReadOnlyMemory<byte> bytes)
    {
        using var document = JsonDocument.Parse(bytes);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("status", out var status)
            || status.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        ServerAvailability? availability = status.GetString() switch
        {
            "online" => ServerAvailability.Online,
            "maintenance" => ServerAvailability.Maintenance,
            "offline" => ServerAvailability.Offline,
            _ => null,
        };
        if (availability is null)
        {
            return null;
        }

        int? players = root.TryGetProperty("playersOnline", out var count)
            && count.ValueKind == JsonValueKind.Number
            && count.TryGetInt32(out var number)
            && number >= 0
                ? number
                : null;
        return new ServerStatus(availability.Value, players);
    }

    [SuppressMessage("Design", "CA1031", Justification = "The contract: the probe never throws.")]
    private async Task<ServerStatus?> AskWebAsync(CancellationToken cancellationToken)
    {
        if (this._options.Endpoints.ServerStatusUrl is not { } url)
        {
            return null;
        }

        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(this._timeout);
            using var response = await this._http.GetAsync(url, null, this._timeout, limit.Token).ConfigureAwait(false);
            if (response.Message.StatusCode != HttpStatusCode.OK)
            {
                this.LogWebStatus(response.Message.StatusCode);
                return null;
            }

            // One byte more than the limit shows that the answer is too long.
            var buffer = new byte[this._options.Limits.MaxStatusBytes + 1];
            var length = 0;
            int read;
            while (length < buffer.Length
                && (read = await response.ReadAsync(buffer.AsMemory(length), limit.Token).ConfigureAwait(false)) > 0)
            {
                length += read;
            }

            return length < buffer.Length ? Parse(buffer.AsMemory(0, length)) : null;
        }
        catch (Exception exception)
        {
            this.LogWebUnusable(exception.Message);
            return null;
        }
    }

    [SuppressMessage("Design", "CA1031", Justification = "The contract: the probe never throws.")]
    private async Task<ServerStatus> ConnectAsync(ServerEndpoint server, CancellationToken cancellationToken)
    {
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(this._timeout);
            using var client = new TcpClient();
            await client.ConnectAsync(server.Host, server.Port, limit.Token).ConfigureAwait(false);
            return new ServerStatus(ServerAvailability.Online, null);
        }
        catch (Exception exception)
        {
            this.LogServerUnreachable(exception.Message);
            return Unknown;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "The web answered the state of the server with {Status}.")]
    private partial void LogWebStatus(HttpStatusCode status);

    [LoggerMessage(Level = LogLevel.Information, Message = "The web gave no server state: {Detail}")]
    private partial void LogWebUnusable(string detail);

    [LoggerMessage(Level = LogLevel.Information, Message = "The game server cannot be reached: {Error}")]
    private partial void LogServerUnreachable(string error);
}
