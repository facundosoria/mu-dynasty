// <copyright file="ThrottledFileDownloader.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

using System.IO;
using System.Net.Http;
using MuDynasty.Launcher.Core.Transfer;
using Velopack.Sources;

/// <summary>
/// The downloader of Velopack, bounded in size and, if asked, held to the speed limit of the player. A package which
/// grows past the largest size is refused and what was written of it is deleted, whatever the feed announced; the hash
/// could only refuse it after the last byte. The feed, a small text, is neither bounded nor limited.
/// </summary>
internal sealed class ThrottledFileDownloader : HttpClientFileDownloader
{
    private readonly IBandwidthLimiter? _limiter;
    private readonly long _maxBytes;
    private volatile LauncherPackageRejectedException? _refusal;

    /// <summary>Initializes a new instance of the <see cref="ThrottledFileDownloader"/> class.</summary>
    /// <param name="limiter">The speed limit, which may change while a download runs; <see langword="null"/> means
    /// none.</param>
    /// <param name="maxBytes">The largest package.</param>
    public ThrottledFileDownloader(IBandwidthLimiter? limiter, long maxBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBytes);
        this._limiter = limiter;
        this._maxBytes = maxBytes;
    }

    /// <inheritdoc />
    public override async Task DownloadFile(
        string url,
        string targetFile,
        Action<int> progress,
        IDictionary<string, string>? headers = null,
        double timeout = 30,
        CancellationToken cancelToken = default)
    {
        try
        {
            await base.DownloadFile(url, targetFile, progress, headers, timeout, cancelToken).ConfigureAwait(false);
        }
        catch (LauncherPackageRejectedException)
        {
            File.Delete(targetFile);
            throw;
        }
    }

    /// <inheritdoc />
    protected override async Task DownloadToStreamInternal(
        HttpClient client, string requestUri, Stream destination, Action<int>? progress = null, CancellationToken cancelToken = default)
    {
        // Velopack tries a failed address again in small letters; a refused package is not taken a second time.
        if (this._refusal is { } refusal)
        {
            throw new LauncherPackageRejectedException(refusal.Message, refusal);
        }

        var throttled = new ThrottledWriteStream(destination, this._limiter, this._maxBytes, cancelToken);
        await using (throttled.ConfigureAwait(false))
        {
            try
            {
                await base.DownloadToStreamInternal(client, requestUri, throttled, progress, cancelToken).ConfigureAwait(false);
            }
            catch (LauncherPackageRejectedException exception)
            {
                this._refusal = exception;
                throw;
            }
        }
    }
}
