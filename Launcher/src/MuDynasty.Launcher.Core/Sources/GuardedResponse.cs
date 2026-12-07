// <copyright file="GuardedResponse.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Sources;

/// <summary>A response whose body is read with a limit on the time without progress.</summary>
internal sealed class GuardedResponse : IDisposable
{
    private readonly CancellationTokenSource _timeout;
    private readonly TimeSpan _idleTimeout;
    private Stream? _body;

    /// <summary>Initializes a new instance of the <see cref="GuardedResponse"/> class.</summary>
    /// <param name="message">The response.</param>
    /// <param name="timeout">A source linked to the token of the caller; the response owns it.</param>
    /// <param name="idleTimeout">How long one read may take.</param>
    public GuardedResponse(HttpResponseMessage message, CancellationTokenSource timeout, TimeSpan idleTimeout)
    {
        this.Message = message;
        this._timeout = timeout;
        this._idleTimeout = idleTimeout;
    }

    /// <summary>Gets the response.</summary>
    public HttpResponseMessage Message { get; }

    /// <summary>Reads the next bytes of the body.</summary>
    /// <param name="buffer">Where to.</param>
    /// <param name="cancellationToken">The token of the caller.</param>
    /// <returns>The number of bytes, zero at the end.</returns>
    /// <exception cref="HttpFetchException">When the connection breaks or nothing arrives in time.</exception>
    public async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        try
        {
            this._timeout.CancelAfter(this._idleTimeout);
            this._body ??= await this.Message.Content.ReadAsStreamAsync(this._timeout.Token).ConfigureAwait(false);
            var read = await this._body.ReadAsync(buffer, this._timeout.Token).ConfigureAwait(false);

            // The time which the caller needs for the bytes does not count.
            this._timeout.CancelAfter(Timeout.InfiniteTimeSpan);
            return read;
        }
        catch (Exception exception) when (GuardedHttp.IsNetworkFailure(exception, cancellationToken))
        {
            throw new HttpFetchException(ManifestFetchFailure.Network, "The download broke off.", exception);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        this.Message.Dispose();
        this._timeout.Dispose();
    }
}
