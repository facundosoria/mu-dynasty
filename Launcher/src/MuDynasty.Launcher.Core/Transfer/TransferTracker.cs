// <copyright file="TransferTracker.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>Collects the progress of the parallel downloads.</summary>
internal sealed class TransferTracker
{
    private static readonly TimeSpan ReportInterval = TimeSpan.FromMilliseconds(100);

    private readonly Lock _lock = new();
    private readonly Dictionary<Sha256Hash, long> _downloaded = [];
    private readonly Dictionary<Sha256Hash, int> _filesByContent;
    private readonly IProgress<TransferProgress>? _progress;
    private readonly TimeProvider _timeProvider;
    private readonly SpeedMeter _speed;
    private readonly long _bytesTotal;
    private readonly int _filesTotal;
    private long _bytesDone;
    private int _filesDone;
    private long? _reportedAt;

    /// <summary>Initializes a new instance of the <see cref="TransferTracker"/> class.</summary>
    /// <param name="files">The files to fetch.</param>
    /// <param name="bytesTotal">All stored bytes.</param>
    /// <param name="progress">Receives the progress.</param>
    /// <param name="timeProvider">The clock.</param>
    public TransferTracker(IReadOnlyList<ManifestFile> files, long bytesTotal, IProgress<TransferProgress>? progress, TimeProvider timeProvider)
    {
        this._filesByContent = files.GroupBy(file => file.Sha256).ToDictionary(group => group.Key, group => group.Count());
        this._filesTotal = files.Count;
        this._bytesTotal = bytesTotal;
        this._progress = progress;
        this._timeProvider = timeProvider;
        this._speed = new SpeedMeter(timeProvider);
    }

    /// <summary>Counts bytes which came over the network.</summary>
    /// <param name="bytes">The number of bytes.</param>
    public void Received(int bytes)
    {
        lock (this._lock)
        {
            this._speed.Add(bytes);
        }
    }

    /// <summary>Sets how much of a stored object is on disk.</summary>
    /// <param name="packedSha256">The object.</param>
    /// <param name="bytes">The bytes on disk.</param>
    public void SetDownloaded(Sha256Hash packedSha256, long bytes)
    {
        lock (this._lock)
        {
            this._bytesDone += bytes - this._downloaded.GetValueOrDefault(packedSha256);
            this._downloaded[packedSha256] = bytes;
            this.Report(force: false);
        }
    }

    /// <summary>Counts the files whose content is staged.</summary>
    /// <param name="sha256">The content.</param>
    public void Staged(Sha256Hash sha256)
    {
        lock (this._lock)
        {
            this._filesDone += this._filesByContent.GetValueOrDefault(sha256);
            this.Report(force: true);
        }
    }

    /// <summary>Reports the current numbers.</summary>
    public void Flush()
    {
        lock (this._lock)
        {
            this.Report(force: true);
        }
    }

    // Reports inside the lock, so that the reports arrive in order.
    private void Report(bool force)
    {
        if (this._progress is null)
        {
            return;
        }

        var now = this._timeProvider.GetTimestamp();
        if (!force && this._reportedAt is { } last && this._timeProvider.GetElapsedTime(last, now) < ReportInterval)
        {
            return;
        }

        this._reportedAt = now;
        var speed = this._speed.GetBytesPerSecond();
        TimeSpan? remaining = speed > 0 ? TimeSpan.FromSeconds((this._bytesTotal - this._bytesDone) / speed) : null;
        this._progress.Report(new TransferProgress(this._bytesDone, this._bytesTotal, this._filesDone, this._filesTotal, speed, remaining));
    }
}
