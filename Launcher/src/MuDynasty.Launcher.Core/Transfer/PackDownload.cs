// <copyright file="PackDownload.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Sources;

/// <summary>
/// Downloads the wanted objects of one pack. Normally only their ranges are requested; a server without range
/// support sends the whole pack, which is then kept as a resumable file and cut apart.
/// </summary>
internal sealed partial class PackDownload
{
    private const int MaxChunkBytes = 64 * 1024;
    private const int MinChunkBytes = 1024;
    private const int LimitedChunksPerSecond = 10;
    private const int CorruptDownloadsPerMirror = 2;

    private readonly TransferContext _context;
    private readonly ManifestPack _pack;
    private readonly IReadOnlyList<ObjectJob> _jobs;
    private bool _wholePack;

    /// <summary>Initializes a new instance of the <see cref="PackDownload"/> class.</summary>
    /// <param name="context">What all downloads of an update share.</param>
    /// <param name="pack">The pack.</param>
    /// <param name="jobs">The wanted objects of the pack.</param>
    public PackDownload(TransferContext context, ManifestPack pack, IEnumerable<ObjectJob> jobs)
    {
        this._context = context;
        this._pack = pack;
        this._jobs = [.. jobs.OrderBy(job => job.Stored.Offset)];
    }

    private IEnumerable<ObjectJob> Pending => this._jobs.Where(job => !job.IsStaged);

    private ObjectStager Stager => this._context.Stager;

    private string PackPath => this.Stager.PackPath(this._pack.Sha256);

    /// <summary>Downloads and stages every object, trying the mirrors in order.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    /// <exception cref="ObjectUnavailableException">When no mirror delivers.</exception>
    public async ValueTask RunAsync(CancellationToken cancellationToken)
    {
        await this.StageCompletePartsAsync(cancellationToken).ConfigureAwait(false);
        this._wholePack = File.Exists(this.PackPath);

        Exception? lastError = null;
        foreach (var mirror in this._context.Mirrors)
        {
            var url = new Uri(mirror, this._pack.Sha256.ToString());
            var failures = 0;
            var corrupt = 0;
            while (this.Pending.Any())
            {
                try
                {
                    if (await this.FetchNextAsync(url, cancellationToken).ConfigureAwait(false))
                    {
                        failures = 0;
                    }
                }
                catch (ObjectCorruptException exception)
                {
                    // The wrong data is gone, so the next attempt starts from zero.
                    lastError = exception;
                    LogAttemptFailed(this._context.Logger, url.Host, exception.Message);
                    if (++corrupt >= CorruptDownloadsPerMirror)
                    {
                        break;
                    }
                }
                catch (HttpFetchException exception)
                {
                    lastError = exception;
                    LogAttemptFailed(this._context.Logger, url.Host, exception.Message);
                    if (!exception.IsTransient || ++failures >= this._context.AttemptsPerMirror)
                    {
                        break;
                    }

                    var delay = RetryBackoff.GetDelay(failures - 1, Random.Shared.NextDouble());
                    await this._context.DelayAsync(delay, cancellationToken).ConfigureAwait(false);
                }
            }

            if (!this.Pending.Any())
            {
                return;
            }
        }

        throw new ObjectUnavailableException(this.Pending.First().File, lastError);
    }

    private static void CheckContentRange(GuardedResponse response, long expectedStart)
    {
        var contentRange = response.Message.Content.Headers.ContentRange;
        if (contentRange is not { Unit: "bytes" } || contentRange.From != expectedStart)
        {
            throw new HttpFetchException(ManifestFetchFailure.HttpStatus, "The server sent another range than requested.");
        }
    }

    private static HttpFetchException StatusFailure(GuardedResponse response)
        => new(response.Message.StatusCode, $"The server answered {(int)response.Message.StatusCode}.");

    [LoggerMessage(Level = LogLevel.Warning, Message = "A download from {Source} failed: {Detail}")]
    private static partial void LogAttemptFailed(ILogger logger, string source, string detail);

    private void ResetProgress(IEnumerable<ObjectJob> jobs)
    {
        foreach (var job in jobs)
        {
            this._context.Tracker.SetDownloaded(job.Stored.PackedSha256, 0);
        }
    }

    // Objects which are complete in the cache, for example after a pause, need no request.
    private async ValueTask StageCompletePartsAsync(CancellationToken cancellationToken)
    {
        foreach (var job in this.Pending.ToList())
        {
            var part = this.Stager.PartPath(job);
            if (job.Stored.PackedSize == 0)
            {
                await this.Stager.Create(part).DisposeAsync().ConfigureAwait(false);
            }
            else if (this.Stager.UsableLength(part, job.Stored.PackedSize) < job.Stored.PackedSize)
            {
                continue;
            }

            try
            {
                await this.StageAsync(job, cancellationToken).ConfigureAwait(false);
            }
            catch (ObjectCorruptException exception)
            {
                if (job.Stored.PackedSize == 0)
                {
                    // Nothing could be downloaded which would be different.
                    throw new ObjectUnavailableException(job.File, exception);
                }

                LogAttemptFailed(this._context.Logger, "cache", exception.Message);
            }
        }
    }

    private async ValueTask StageAsync(ObjectJob job, CancellationToken cancellationToken)
    {
        try
        {
            await this.Stager.StageAsync(job, cancellationToken).ConfigureAwait(false);
        }
        catch (ObjectCorruptException)
        {
            this.ResetProgress([job]);
            throw;
        }

        this._context.Tracker.SetDownloaded(job.Stored.PackedSha256, job.Stored.PackedSize);
        foreach (var output in job.Outputs)
        {
            this._context.Tracker.Staged(output.Sha256);
        }
    }

    // Makes one request. Returns false when it only found out that the request has to be made differently.
    private ValueTask<bool> FetchNextAsync(Uri url, CancellationToken cancellationToken)
        => this._wholePack ? this.FetchWholePackAsync(url, cancellationToken) : this.FetchRangeAsync(url, cancellationToken);

    private async ValueTask<bool> FetchRangeAsync(Uri url, CancellationToken cancellationToken)
    {
        var wanted = this.Pending
            .Select(job => new ByteRange(
                job.Stored.Offset + this.Stager.UsableLength(this.Stager.PartPath(job), job.Stored.PackedSize),
                job.End))
            .ToList();
        var range = ByteRange.Merge(wanted)[0];
        var inRange = this.Pending.Where(job => job.Stored.Offset < range.End).ToList();

        using var response = await this.GetAsync(url, new RangeHeaderValue(range.Start, range.End - 1), cancellationToken).ConfigureAwait(false);
        switch (response.Message.StatusCode)
        {
            case HttpStatusCode.PartialContent:
                CheckContentRange(response, range.Start);
                await this.ReceiveRangeAsync(response, range, inRange, cancellationToken).ConfigureAwait(false);
                return true;

            case HttpStatusCode.OK:
                this._wholePack = true;
                await this.ReceivePackAsync(response, 0, cancellationToken).ConfigureAwait(false);
                return true;

            case HttpStatusCode.RequestedRangeNotSatisfiable:
                // The partial data is dropped and the next request asks without a range.
                foreach (var job in inRange)
                {
                    this.Stager.Delete(this.Stager.PartPath(job));
                }

                this.ResetProgress(inRange);
                this._wholePack = true;
                return false;

            default:
                throw StatusFailure(response);
        }
    }

    private async ValueTask<bool> FetchWholePackAsync(Uri url, CancellationToken cancellationToken)
    {
        var path = this.PackPath;
        var have = this.Stager.UsableLength(path, this._pack.Size);
        if (have == this._pack.Size)
        {
            await this.CutApartAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }

        var range = have > 0 ? new RangeHeaderValue(have, null) : null;
        using var response = await this.GetAsync(url, range, cancellationToken).ConfigureAwait(false);
        switch (response.Message.StatusCode)
        {
            case HttpStatusCode.PartialContent when range is not null:
                CheckContentRange(response, have);
                await this.ReceivePackAsync(response, have, cancellationToken).ConfigureAwait(false);
                return true;

            case HttpStatusCode.OK:
                await this.ReceivePackAsync(response, 0, cancellationToken).ConfigureAwait(false);
                return true;

            case HttpStatusCode.RequestedRangeNotSatisfiable when range is not null:
                this.Stager.Delete(path);
                this.ResetProgress(this.Pending);
                return false;

            default:
                throw StatusFailure(response);
        }
    }

    private Task<GuardedResponse> GetAsync(Uri url, RangeHeaderValue? range, CancellationToken cancellationToken)
        => this._context.Http.GetAsync(url, range, this._context.RequestTimeout, cancellationToken);

    // Splits the bytes of a range into the partial files of the objects, and skips the gaps between them.
    private async ValueTask ReceiveRangeAsync(GuardedResponse response, ByteRange range, List<ObjectJob> jobs, CancellationToken cancellationToken)
    {
        var buffer = new byte[MaxChunkBytes];
        var position = range.Start;
        var next = 0;
        FileStream? part = null;
        try
        {
            while (position < range.End)
            {
                var read = await this.ReceiveAsync(response, buffer, range.End - position, cancellationToken).ConfigureAwait(false);
                var chunkEnd = position + read;
                while (next < jobs.Count && jobs[next].Stored.Offset < chunkEnd)
                {
                    var job = jobs[next];
                    part ??= this.Stager.OpenToContinue(this.Stager.PartPath(job));
                    var from = Math.Max(position, job.Stored.Offset + part.Length);
                    var to = Math.Min(chunkEnd, job.End);
                    if (to > from)
                    {
                        part.Seek(0, SeekOrigin.End);
                        await part.WriteAsync(buffer.AsMemory((int)(from - position), (int)(to - from)), cancellationToken).ConfigureAwait(false);
                        this._context.Tracker.SetDownloaded(job.Stored.PackedSha256, part.Length);
                    }

                    if (part.Length < job.Stored.PackedSize)
                    {
                        break;
                    }

                    await part.DisposeAsync().ConfigureAwait(false);
                    part = null;
                    next++;
                    await this.StageAsync(job, cancellationToken).ConfigureAwait(false);
                }

                position = chunkEnd;
            }
        }
        finally
        {
            if (part is not null)
            {
                await part.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    private async ValueTask ReceivePackAsync(GuardedResponse response, long start, CancellationToken cancellationToken)
    {
        // A resumed pack which turned out to be foreign is empty now; cutting it apart notices the wrong content.
        var file = start == 0 ? this.Stager.Create(this.PackPath) : this.Stager.OpenToContinue(this.PackPath);
        await using (file.ConfigureAwait(false))
        {
            file.Seek(start, SeekOrigin.Begin);
            var buffer = new byte[MaxChunkBytes];
            for (var position = start; position < this._pack.Size;)
            {
                var read = await this.ReceiveAsync(response, buffer, this._pack.Size - position, cancellationToken).ConfigureAwait(false);
                await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                position += read;
                foreach (var job in this.Pending)
                {
                    var onDisk = Math.Clamp(position - job.Stored.Offset, 0, job.Stored.PackedSize);
                    this._context.Tracker.SetDownloaded(job.Stored.PackedSha256, onDisk);
                }
            }
        }

        await this.CutApartAsync(cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask CutApartAsync(CancellationToken cancellationToken)
    {
        var path = this.PackPath;
        try
        {
            var pack = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            await using (pack.ConfigureAwait(false))
            {
                var buffer = new byte[MaxChunkBytes];
                foreach (var job in this.Pending.ToList())
                {
                    pack.Seek(job.Stored.Offset, SeekOrigin.Begin);
                    var part = this.Stager.Create(this.Stager.PartPath(job));
                    await using (part.ConfigureAwait(false))
                    {
                        for (var remaining = job.Stored.PackedSize; remaining > 0;)
                        {
                            var wanted = (int)Math.Min(buffer.Length, remaining);
                            await pack.ReadExactlyAsync(buffer.AsMemory(0, wanted), cancellationToken).ConfigureAwait(false);
                            await part.WriteAsync(buffer.AsMemory(0, wanted), cancellationToken).ConfigureAwait(false);
                            remaining -= wanted;
                        }
                    }

                    await this.StageAsync(job, cancellationToken).ConfigureAwait(false);
                }
            }
        }
        catch (ObjectCorruptException)
        {
            this.Stager.Delete(path);
            this.ResetProgress(this.Pending);
            throw;
        }

        this.Stager.Delete(path);
    }

    // Reads at most the wanted bytes: whatever a server sends beyond them is never looked at.
    private async ValueTask<int> ReceiveAsync(GuardedResponse response, byte[] buffer, long wanted, CancellationToken cancellationToken)
    {
        var chunk = this._context.Limiter.MaxBytesPerSecond is { } limit
            ? (int)Math.Clamp(limit / LimitedChunksPerSecond, MinChunkBytes, buffer.Length)
            : buffer.Length;
        var read = await response.ReadAsync(buffer.AsMemory(0, (int)Math.Min(chunk, wanted)), cancellationToken).ConfigureAwait(false);
        if (read == 0)
        {
            throw new HttpFetchException(ManifestFetchFailure.Network, "The response ended too early.");
        }

        this._context.Tracker.Received(read);
        await this._context.Limiter.WaitAsync(read, cancellationToken).ConfigureAwait(false);
        return read;
    }
}
