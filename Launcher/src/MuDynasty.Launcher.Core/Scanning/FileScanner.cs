// <copyright file="FileScanner.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Scanning;

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Storage;

/// <summary>Compares the files of the game folder with a manifest.</summary>
internal sealed partial class FileScanner : IFileScanner
{
    private const int MaxWorkers = 8;

    private readonly InstallLayout _layout;
    private readonly IFileHasher _hasher;
    private readonly ILogger<FileScanner> _logger;

    /// <summary>Initializes a new instance of the <see cref="FileScanner"/> class.</summary>
    /// <param name="layout">The installation folders.</param>
    /// <param name="hasher">The hasher.</param>
    /// <param name="logger">The logger.</param>
    public FileScanner(InstallLayout layout, IFileHasher hasher, ILogger<FileScanner> logger)
    {
        this._layout = layout;
        this._hasher = hasher;
        this._logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask<ScanReport> ScanAsync(
        VerifiedManifest manifest,
        LocalIndex? index,
        ScanMode mode,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        var files = manifest.Manifest.Files;
        var states = new FileState[files.Count];
        var observed = new ConcurrentDictionary<ManifestPath, LocalFileRecord>();
        var toHash = new List<(int Position, string FullPath, LocalFileRecord Found)>();
        for (var position = 0; position < files.Count; position++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var file = files[position];
            var (state, fullPath, found) = this.Inspect(file);
            if (found is null)
            {
                states[position] = state;
            }
            else if (mode == ScanMode.Quick && IsTrusted(file, found, index))
            {
                states[position] = FileState.Ok;
                observed[file.Path] = found;
            }
            else
            {
                toHash.Add((position, fullPath, found));
            }
        }

        var bytesToHash = toHash.Sum(item => item.Found.Size);
        var filesDone = files.Count - toHash.Count;
        long bytesHashed = 0;
        var progressLock = new Lock();
        progress?.Report(new ScanProgress(filesDone, files.Count, bytesHashed, bytesToHash));

        var parallel = new ParallelOptions
        {
            MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, MaxWorkers),
            CancellationToken = cancellationToken,
        };
        await Parallel.ForEachAsync(toHash, parallel, async (item, token) =>
        {
            var file = files[item.Position];
            var matches = await this.MatchesAsync(file, item.FullPath, token).ConfigureAwait(false);
            states[item.Position] = matches ? FileState.Ok : FileState.Modified;
            if (matches)
            {
                observed[file.Path] = item.Found;
            }

            lock (progressLock)
            {
                filesDone++;
                bytesHashed += item.Found.Size;
                progress?.Report(new ScanProgress(filesDone, files.Count, bytesHashed, bytesToHash));
            }
        }).ConfigureAwait(false);

        var findings = files.Select((file, position) => new FileFinding(file, states[position])).ToList();
        return new ScanReport(mode, findings, new Dictionary<ManifestPath, LocalFileRecord>(observed));
    }

    // Data files are trusted when nothing about them changed since they were last verified as this very content.
    private static bool IsTrusted(ManifestFile file, LocalFileRecord found, LocalIndex? index)
        => file.Kind == FileKind.Data
            && index is not null
            && index.Files.TryGetValue(file.Path, out var known)
            && known == found;

    // A record is returned only for a file whose content still decides; its hash is the expected one.
    private (FileState State, string FullPath, LocalFileRecord? Found) Inspect(ManifestFile file)
    {
        var fullPath = file.Path.ToFullPath(this._layout.GameDirectory);
        try
        {
            SafePath.Ensure(this._layout.Root, fullPath);
            var info = new FileInfo(fullPath);
            if (!info.Exists)
            {
                return (FileState.Missing, fullPath, null);
            }

            return info.Length == file.Size
                ? (FileState.Ok, fullPath, new LocalFileRecord(info.Length, info.LastWriteTimeUtc, file.Sha256))
                : (FileState.Modified, fullPath, null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            this.LogUnverifiable(file.Path.Value, exception.GetType().Name);
            return (FileState.Modified, fullPath, null);
        }
    }

    private async ValueTask<bool> MatchesAsync(ManifestFile file, string fullPath, CancellationToken cancellationToken)
    {
        try
        {
            return await this._hasher.HashFileAsync(fullPath, cancellationToken).ConfigureAwait(false) == file.Sha256;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // What cannot be read cannot be verified.
            this.LogUnverifiable(file.Path.Value, exception.GetType().Name);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The file {Path} cannot be verified ({Error}).")]
    private partial void LogUnverifiable(string path, string error);
}
