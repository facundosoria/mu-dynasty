// <copyright file="ManifestProvider.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Sources;

using System.Net;
using Microsoft.Extensions.Logging;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Storage;

/// <summary>Gets the keys document and then the manifest from the configured sources.</summary>
internal sealed partial class ManifestProvider : IManifestProvider
{
    private const string ChannelPlaceholder = "{channel}";
    private const string EscapedChannelPlaceholder = "%7Bchannel%7D";
    private const int ReadBufferSize = 64 * 1024;

    private static readonly TimeSpan ClockSkewTolerance = TimeSpan.FromHours(24);

    private readonly GuardedHttp _http;
    private readonly LauncherCoreOptions _options;
    private readonly InstallLayout _layout;
    private readonly ILauncherStateStore _stateStore;
    private readonly IKeysReader _keysReader;
    private readonly IManifestReader _manifestReader;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ManifestProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="ManifestProvider"/> class.</summary>
    /// <param name="httpClient">A client which does not follow redirections by itself.</param>
    /// <param name="options">The options.</param>
    /// <param name="layout">The installation folders.</param>
    /// <param name="stateStore">The launcher state.</param>
    /// <param name="keysReader">The reader of keys documents.</param>
    /// <param name="manifestReader">The reader of manifests.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="logger">The logger.</param>
    public ManifestProvider(
        HttpClient httpClient,
        LauncherCoreOptions options,
        InstallLayout layout,
        ILauncherStateStore stateStore,
        IKeysReader keysReader,
        IManifestReader manifestReader,
        TimeProvider timeProvider,
        ILogger<ManifestProvider> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        this._http = new GuardedHttp(httpClient, options.Endpoints);
        this._options = options;
        this._layout = layout;
        this._stateStore = stateStore;
        this._keysReader = keysReader;
        this._manifestReader = manifestReader;
        this._timeProvider = timeProvider;
        this._logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask<VerifiedManifest> GetLatestAsync(CancellationToken cancellationToken)
    {
        var attempts = new List<(Uri Source, ManifestFetchFailure Failure, Exception? Error)>();
        var state = await this._stateStore.LoadAsync(cancellationToken).ConfigureAwait(false);

        var keys = await this.GetKeysAsync(state, attempts, cancellationToken).ConfigureAwait(false)
            ?? throw new ManifestUnavailableException(attempts);
        state = state with { LastKeysVersion = Math.Max(state.LastKeysVersion, keys.Document.Version) };
        await this._stateStore.SaveAsync(state, cancellationToken).ConfigureAwait(false);

        var minimumSequence = Math.Max(state.LastSequence, this._options.CompiledMinimumSequence);
        var channel = ChannelNames.Get(this._options.Channel);
        foreach (var template in this._options.Endpoints.ManifestUrls)
        {
            var source = new Uri(template.OriginalString
                .Replace(ChannelPlaceholder, channel, StringComparison.Ordinal)
                .Replace(EscapedChannelPlaceholder, channel, StringComparison.OrdinalIgnoreCase));
            try
            {
                var bytes = await this.FetchAsync(source, this._options.Limits.MaxEnvelopeBytes, cancellationToken).ConfigureAwait(false);
                var options = new ManifestReadOptions(this._options.Channel, minimumSequence, this._timeProvider.GetUtcNow(), ClockSkewTolerance);
                var manifest = this._manifestReader.Read(bytes, options, keys);
                this.CheckUrls(manifest.Manifest);

                state = state with { LastSequence = Math.Max(state.LastSequence, manifest.Manifest.Sequence) };
                await this._stateStore.SaveAsync(state, cancellationToken).ConfigureAwait(false);
                return manifest;
            }
            catch (HttpFetchException exception)
            {
                this.Record(attempts, source, exception.Failure, exception);
            }
            catch (ManifestRejectedException exception)
            {
                this.Record(attempts, source, ManifestFetchFailure.Rejected, exception);
            }
        }

        throw new ManifestUnavailableException(attempts);
    }

    private async ValueTask<VerifiedKeys?> GetKeysAsync(
        LauncherState state,
        List<(Uri Source, ManifestFetchFailure Failure, Exception? Error)> attempts,
        CancellationToken cancellationToken)
    {
        var minimumVersion = Math.Max(state.LastKeysVersion, this._options.CompiledMinimumKeysVersion);
        foreach (var source in this._options.KeysUrls)
        {
            try
            {
                var bytes = await this.FetchAsync(source, this._options.Limits.MaxKeysBytes, cancellationToken).ConfigureAwait(false);
                var keys = this.ReadKeys(bytes, minimumVersion);

                // The copy is written before the version is remembered, so that it never lags behind it.
                await AtomicFile.WriteAsync(this._layout.Root, this._layout.KeysCachePath, bytes, cancellationToken).ConfigureAwait(false);
                return keys;
            }
            catch (HttpFetchException exception)
            {
                this.Record(attempts, source, exception.Failure, exception);
            }
            catch (KeysRejectedException exception)
            {
                this.Record(attempts, source, ManifestFetchFailure.Rejected, exception);
            }
        }

        return await this.ReadCachedKeysAsync(minimumVersion, cancellationToken).ConfigureAwait(false);
    }

    private VerifiedKeys ReadKeys(byte[] bytes, long minimumVersion)
        => this._keysReader.Read(bytes, new KeysReadOptions(minimumVersion, this._timeProvider.GetUtcNow(), ClockSkewTolerance));

    private async ValueTask<VerifiedKeys?> ReadCachedKeysAsync(long minimumVersion, CancellationToken cancellationToken)
    {
        try
        {
            var path = SafePath.Ensure(this._layout.Root, this._layout.KeysCachePath);
            var file = new FileInfo(path);
            if (!file.Exists || file.Length > this._options.Limits.MaxKeysBytes)
            {
                return null;
            }

            var bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
            return this.ReadKeys(bytes, minimumVersion);
        }
        catch (Exception exception) when (exception is KeysRejectedException or IOException or UnauthorizedAccessException)
        {
            this.LogCachedKeysUnusable(exception.GetType().Name);
            return null;
        }
    }

    // Reads at most one byte more than the limit, so that the reader sees that the document is too large.
    private async Task<byte[]> FetchAsync(Uri source, long maxBytes, CancellationToken cancellationToken)
    {
        using var response = await this._http
            .GetAsync(source, null, this._options.Transfer.RequestTimeout, cancellationToken)
            .ConfigureAwait(false);
        if (response.Message.StatusCode != HttpStatusCode.OK)
        {
            throw new HttpFetchException(ManifestFetchFailure.HttpStatus, $"The server answered {(int)response.Message.StatusCode}.");
        }

        using var content = new MemoryStream();
        var buffer = new byte[ReadBufferSize];
        var remaining = maxBytes + 1;
        while (remaining > 0)
        {
            var wanted = (int)Math.Min(buffer.Length, remaining);
            var read = await response.ReadAsync(buffer.AsMemory(0, wanted), cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            await content.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            remaining -= read;
        }

        return content.ToArray();
    }

    // R13: the reader is pure and does not know the allowed hosts.
    private void CheckUrls(ClientManifest manifest)
    {
        IEnumerable<Uri> urls = manifest.BaseUrls;
        if (manifest.Launcher is not null)
        {
            urls = urls.Append(manifest.Launcher.Feed);
        }

        var refused = urls.FirstOrDefault(url => !UrlPolicy.IsAllowed(url, this._options.Endpoints));
        if (refused is not null)
        {
            throw new ManifestRejectedException(ManifestRejectionReason.InvalidUrl, $"The URL on '{refused.Host}' is not allowed.");
        }
    }

    private void Record(
        List<(Uri Source, ManifestFetchFailure Failure, Exception? Error)> attempts,
        Uri source,
        ManifestFetchFailure failure,
        Exception error)
    {
        this.LogSourceFailed(source.Host, failure, error.Message);
        attempts.Add((source, failure, error));
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The source {Host} failed ({Failure}): {Detail}")]
    private partial void LogSourceFailed(string host, ManifestFetchFailure failure, string detail);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The cached keys document cannot be used ({Error}).")]
    private partial void LogCachedKeysUnusable(string error);
}
