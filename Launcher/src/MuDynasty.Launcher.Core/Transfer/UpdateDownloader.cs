// <copyright file="UpdateDownloader.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

using Microsoft.Extensions.Logging;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Planning;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Storage;

/// <summary>Downloads the files of a plan into the staged folder, several packs at once.</summary>
internal sealed class UpdateDownloader : IUpdateDownloader
{
    private const int SpaceMarginDivisor = 10;

    // The HRESULT values of the Windows errors ERROR_DISK_FULL and ERROR_HANDLE_DISK_FULL.
    private const int DiskFull = unchecked((int)0x80070070);
    private const int HandleDiskFull = unchecked((int)0x80070027);

    private readonly GuardedHttp _http;
    private readonly TransferOptions _options;
    private readonly InstallLayout _layout;
    private readonly IBandwidthLimiter _limiter;
    private readonly IFileHasher _hasher;
    private readonly IDiskSpaceProbe _diskSpace;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<UpdateDownloader> _logger;
    private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;

    /// <summary>Initializes a new instance of the <see cref="UpdateDownloader"/> class.</summary>
    /// <param name="httpClient">A client which does not follow redirections by itself.</param>
    /// <param name="options">The options.</param>
    /// <param name="layout">The installation folders.</param>
    /// <param name="limiter">The speed limit.</param>
    /// <param name="hasher">The hasher.</param>
    /// <param name="diskSpace">The free space.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="delayAsync">Waits between two attempts; the default waits on the clock.</param>
    public UpdateDownloader(
        HttpClient httpClient,
        LauncherCoreOptions options,
        InstallLayout layout,
        IBandwidthLimiter limiter,
        IFileHasher hasher,
        IDiskSpaceProbe diskSpace,
        TimeProvider timeProvider,
        ILogger<UpdateDownloader> logger,
        Func<TimeSpan, CancellationToken, Task>? delayAsync = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        this._http = new GuardedHttp(httpClient, options.Endpoints);
        this._options = options.Transfer;
        this._layout = layout;
        this._limiter = limiter;
        this._hasher = hasher;
        this._diskSpace = diskSpace;
        this._timeProvider = timeProvider;
        this._logger = logger;
        this._delayAsync = delayAsync ?? ((delay, token) => Task.Delay(delay, timeProvider, token));
    }

    private int Parallelism => Math.Max(1, this._options.Parallelism);

    /// <inheritdoc />
    public async ValueTask<StagedSet> DownloadAsync(UpdatePlan plan, IProgress<TransferProgress>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plan);
        this._layout.EnsureCreated();
        var stager = new ObjectStager(this._layout, this._hasher);

        // Files with the same content need one staged file; contents with the same stored bytes need one download.
        var jobs = plan.ToFetch
            .DistinctBy(file => file.Sha256)
            .GroupBy(file => file.Object.PackedSha256)
            .Select(group => new ObjectJob([.. group]))
            .ToList();
        var tracker = new TransferTracker(plan.ToFetch, jobs.Sum(job => job.Stored.PackedSize), progress, this._timeProvider);

        long neededBytes = 0;
        var incomplete = new List<ObjectJob>();
        foreach (var job in jobs)
        {
            long missingBytes = 0;
            var missing = false;
            foreach (var output in job.Outputs)
            {
                if (!await stager.IsStagedAsync(output, cancellationToken).ConfigureAwait(false))
                {
                    missing = true;
                    missingBytes += output.Size;
                }
            }

            if (missing)
            {
                var have = stager.UsableLength(stager.PartPath(job), job.Stored.PackedSize);
                tracker.SetDownloaded(job.Stored.PackedSha256, have);
                neededBytes += job.Stored.PackedSize - have + missingBytes;
                if (have < job.Stored.PackedSize)
                {
                    incomplete.Add(job);
                }

                continue;
            }

            job.IsStaged = true;
            tracker.SetDownloaded(job.Stored.PackedSha256, job.Stored.PackedSize);
            foreach (var output in job.Outputs)
            {
                tracker.Staged(output.Sha256);
            }
        }

        var packs = plan.Target.Manifest.Packs.ToDictionary(pack => pack.Sha256);
        neededBytes += this.WholePackReserve(stager, incomplete.Select(job => job.Stored.Pack).Distinct().Select(hash => packs[hash]));
        var requiredBytes = neededBytes + (neededBytes / SpaceMarginDivisor);
        this.CheckDiskSpace(requiredBytes);
        tracker.Flush();

        var context = new TransferContext(
            this._http,
            stager,
            tracker,
            this._limiter,
            plan.Target.Manifest.BaseUrls,
            Math.Max(1, this._options.AttemptsPerMirror),
            this._options.RequestTimeout,
            this._delayAsync,
            this._logger);
        var parallel = new ParallelOptions
        {
            MaxDegreeOfParallelism = this.Parallelism,
            CancellationToken = cancellationToken,
        };
        var downloads = jobs
            .Where(job => !job.IsStaged)
            .GroupBy(job => job.Stored.Pack)
            .Select(group => new PackDownload(context, packs[group.Key], group));
        try
        {
            await Parallel.ForEachAsync(downloads, parallel, (download, token) => download.RunAsync(token)).ConfigureAwait(false);
        }
        catch (IOException exception) when (exception.HResult is DiskFull or HandleDiskFull)
        {
            // Something else filled the drive after the check. The partial files stay, so a later call resumes.
            throw new InsufficientDiskSpaceException(requiredBytes, this._diskSpace.GetAvailableBytes(this._layout.Root));
        }

        tracker.Flush();
        return new StagedSet(plan.ToFetch.ToDictionary(file => file.Path, file => stager.StagedPath(file.Sha256)));
    }

    // A server may ignore ranges, so each pack in flight can also be on disk as a whole while it is cut apart.
    private long WholePackReserve(ObjectStager stager, IEnumerable<ManifestPack> packs)
        => packs
            .Select(pack => pack.Size - stager.UsableLength(stager.PackPath(pack.Sha256), pack.Size))
            .OrderDescending()
            .Take(this.Parallelism)
            .Sum();

    // What is already in the cache does not need room again.
    private void CheckDiskSpace(long requiredBytes)
    {
        if (requiredBytes == 0)
        {
            return;
        }

        var available = this._diskSpace.GetAvailableBytes(this._layout.Root);
        if (available < requiredBytes)
        {
            throw new InsufficientDiskSpaceException(requiredBytes, available);
        }
    }
}
