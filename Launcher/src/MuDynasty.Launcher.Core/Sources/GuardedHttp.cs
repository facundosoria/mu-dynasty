// <copyright file="GuardedHttp.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Sources;

using System.Net;
using System.Net.Http.Headers;
using MuDynasty.Launcher.Core.Configuration;

/// <summary>GET requests which only reach allowed hosts, also across redirections.</summary>
/// <remarks>The handler of the client must not follow redirections by itself.</remarks>
internal sealed class GuardedHttp
{
    /// <summary>How many redirections are followed.</summary>
    public const int MaxRedirects = 3;

    private readonly HttpClient _client;
    private readonly LauncherEndpoints _endpoints;

    /// <summary>Initializes a new instance of the <see cref="GuardedHttp"/> class.</summary>
    /// <param name="client">The HTTP client.</param>
    /// <param name="endpoints">The allowed hosts.</param>
    public GuardedHttp(HttpClient client, LauncherEndpoints endpoints)
    {
        this._client = client;
        this._endpoints = endpoints;
    }

    /// <summary>Tells a network problem apart from a cancellation by the caller.</summary>
    /// <param name="exception">The exception.</param>
    /// <param name="callerToken">The token of the caller.</param>
    /// <returns>Whether the network is to blame.</returns>
    public static bool IsNetworkFailure(Exception exception, CancellationToken callerToken)
        => exception is HttpRequestException or IOException
            || (exception is OperationCanceledException && !callerToken.IsCancellationRequested);

    /// <summary>Requests an address and returns after the response headers.</summary>
    /// <param name="url">The address.</param>
    /// <param name="range">The byte range, if only a part is wanted.</param>
    /// <param name="idleTimeout">How long the answer, and later each read, may take.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The final response, whatever its status is.</returns>
    /// <exception cref="HttpFetchException">When no response arrives or an address is not allowed.</exception>
    public async Task<GuardedResponse> GetAsync(Uri url, RangeHeaderValue? range, TimeSpan idleTimeout, CancellationToken cancellationToken)
    {
        var current = url;
        for (var redirects = 0; ; redirects++)
        {
            if (!UrlPolicy.IsAllowed(current, this._endpoints))
            {
                throw new HttpFetchException(ManifestFetchFailure.HostNotAllowed, $"The address on '{current.Host}' is not allowed.");
            }

            var response = await this.SendAsync(current, range, idleTimeout, cancellationToken).ConfigureAwait(false);
            if (!IsRedirect(response.Message.StatusCode))
            {
                return response;
            }

            var location = response.Message.Headers.Location;
            response.Dispose();
            if (location is null || redirects >= MaxRedirects)
            {
                throw new HttpFetchException(
                    ManifestFetchFailure.HttpStatus,
                    location is null ? "A redirection has no target." : $"More than {MaxRedirects} redirections.");
            }

            current = location.IsAbsoluteUri ? location : new Uri(current, location);
        }
    }

    private static bool IsRedirect(HttpStatusCode status) => status is HttpStatusCode.MovedPermanently
        or HttpStatusCode.Found
        or HttpStatusCode.SeeOther
        or HttpStatusCode.TemporaryRedirect
        or HttpStatusCode.PermanentRedirect;

    private async Task<GuardedResponse> SendAsync(Uri url, RangeHeaderValue? range, TimeSpan idleTimeout, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url)
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionOrLower,
        };
        request.Headers.Range = range;

        // Both belong to the result; they are disposed here only when there is none.
        CancellationTokenSource? timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        HttpResponseMessage? message = null;
        try
        {
            timeout.CancelAfter(idleTimeout);
            message = await this._client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);

            // A client which followed a redirection on its own went around the host check.
            if (message.RequestMessage?.RequestUri is { } answered && answered != url)
            {
                throw new HttpFetchException(ManifestFetchFailure.HostNotAllowed, "The HTTP client followed a redirection by itself.");
            }

            timeout.CancelAfter(Timeout.InfiniteTimeSpan);
            var result = new GuardedResponse(message, timeout, idleTimeout);
            message = null;
            timeout = null;
            return result;
        }
        catch (Exception exception) when (IsNetworkFailure(exception, cancellationToken))
        {
            throw new HttpFetchException(ManifestFetchFailure.Network, $"The request to '{url.Host}' failed.", exception);
        }
        finally
        {
            message?.Dispose();
            timeout?.Dispose();
        }
    }
}
