// <copyright file="JournaledUpdateApplier.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Apply;

using Microsoft.Extensions.Logging;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Planning;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.Core.Transfer;

/// <summary>Moves verified files into the game folder under a journal, so that a power cut never leaves a mix.</summary>
internal sealed partial class JournaledUpdateApplier : IUpdateApplier
{
    /// <summary>How many files get their journal lines with one flush to disk.</summary>
    public const int DefaultJournalBatchSize = 256;

    /// <summary>After about how many files the progress is reported.</summary>
    public const int ProgressInterval = 100;

    private static readonly int VerifyParallelism = Math.Min(Environment.ProcessorCount, 8);

    private readonly InstallLayout _layout;
    private readonly ILocalIndexStore _indexStore;
    private readonly IGameProcessDetector _processDetector;
    private readonly IFileHasher _hasher;
    private readonly ILogger<JournaledUpdateApplier> _logger;
    private readonly IApplyFaultInjector? _faults;
    private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;

    /// <summary>Initializes a new instance of the <see cref="JournaledUpdateApplier"/> class.</summary>
    /// <param name="layout">The installation folders.</param>
    /// <param name="indexStore">The local index.</param>
    /// <param name="processDetector">Finds a running game.</param>
    /// <param name="hasher">The hasher.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="faults">Set by tests only.</param>
    /// <param name="delayAsync">Waits while a file is in use; set by tests only.</param>
    public JournaledUpdateApplier(
        InstallLayout layout,
        ILocalIndexStore indexStore,
        IGameProcessDetector processDetector,
        IFileHasher hasher,
        ILogger<JournaledUpdateApplier> logger,
        IApplyFaultInjector? faults = null,
        Func<TimeSpan, CancellationToken, Task>? delayAsync = null)
    {
        this._layout = layout;
        this._indexStore = indexStore;
        this._processDetector = processDetector;
        this._hasher = hasher;
        this._logger = logger;
        this._faults = faults;
        this._delayAsync = delayAsync ?? Task.Delay;
    }

    /// <summary>Gets the number of files whose journal lines are written together.</summary>
    internal int JournalBatchSize { get; init; } = DefaultJournalBatchSize;

    /// <inheritdoc />
    /// <remarks>
    /// Cancellation only works before the first file moves. After an exception the journal stays, and
    /// <see cref="RecoverAsync"/> restores a consistent installation. A deleted file which is in the way of a new
    /// file or folder of the same name moves first.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// A journal is left over. A plan made before its recovery does not describe the files, so the caller has to
    /// recover, scan and plan again.
    /// </exception>
    public async ValueTask ApplyAsync(
        UpdatePlan plan, StagedSet staged, IProgress<ApplyProgress>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(staged);

        this.ThrowIfGameRuns();
        var journalPath = SafePath.Ensure(this._layout.Root, this._layout.JournalPath);
        if (File.Exists(journalPath))
        {
            throw new InvalidOperationException("An interrupted apply has to be recovered before the next one is planned.");
        }

        this._layout.EnsureCreated();
        var verifying = new ProgressCounter(progress, ApplyActivity.Verifying, plan.ToFetch.Count);
        await this.VerifyStagedAsync(plan, staged, verifying, cancellationToken).ConfigureAwait(false);

        var sequence = plan.Target.Manifest.Sequence;
        var backup = this.BackupDirectoryOf(sequence);

        // A repair has the sequence of the installed version, so old leftovers must not be taken for backups.
        SafePath.DeleteTree(this._layout.Root, backup);

        var blocking = FindBlocking(plan);
        var remainingUses = plan.ToFetch.GroupBy(file => file.Sha256).ToDictionary(group => group.Key, group => group.Count());
        cancellationToken.ThrowIfCancellationRequested();

        this.Before(ApplyStep.Begin);
        using (var journal = ApplyJournal.Create(journalPath))
        {
            journal.Write(new JournalEntry(ApplyStep.Begin, Sequence: sequence));
            this.RunInBatches(journal, plan.ToDelete.Where(blocking.Contains), (path, steps) =>
                this.PlanBackup(steps, ApplyStep.Delete, backup, path, removeEmptyParents: true));

            var installing = new ProgressCounter(progress, ApplyActivity.Installing, plan.ToFetch.Count);
            this.RunInBatches(journal, plan.ToFetch, (file, steps) =>
            {
                this.PlanBackup(steps, ApplyStep.Backup, backup, file.Path);
                var isLastUse = --remainingUses[file.Sha256] == 0;
                steps.Add(this.PlanPlace(file, staged.FullPaths[file.Path], isLastUse, installing));
            });

            this.RunInBatches(journal, plan.ToDelete.Where(path => !blocking.Contains(path)), (path, steps) =>
                this.PlanBackup(steps, ApplyStep.Delete, backup, path));

            var index = this.BuildIndex(plan);
            this.Before(ApplyStep.Commit);
            journal.Write(new JournalEntry(ApplyStep.Commit, Index: LocalIndexDocument.From(index)));

            // From here on the new version is installed, whatever happens.
            this.Before(ApplyStep.IndexSaved);
            await this._indexStore.SaveAsync(index, CancellationToken.None).ConfigureAwait(false);
            journal.Write(new JournalEntry(ApplyStep.IndexSaved));

            this.CleanUp(backup, plan.ToFetch.Select(file => file.Sha256), plan.ToDelete);
            this.Before(ApplyStep.End);
            journal.Write(new JournalEntry(ApplyStep.End));
        }

        this.Before(ApplyStep.CloseJournal);
        File.Delete(journalPath);
    }

    /// <inheritdoc />
    public async ValueTask<JournalRecovery> RecoverAsync(CancellationToken cancellationToken)
    {
        var journalPath = SafePath.Ensure(this._layout.Root, this._layout.JournalPath);
        if (!File.Exists(journalPath))
        {
            return JournalRecovery.NothingToDo;
        }

        this.ThrowIfGameRuns();

        // The recovery can run again from any point, so a file which is briefly in use only repeats it.
        var result = await SharingViolationRetry.RunAsync(
            () => this.RecoverFromAsync(journalPath, cancellationToken),
            this._delayAsync,
            cancellationToken).ConfigureAwait(false);
        this.LogRecovered(result);
        return result;
    }

    // The deleted files which are a folder of a new file, or lie in a folder which becomes a file.
    private static HashSet<ManifestPath> FindBlocking(UpdatePlan plan)
    {
        var files = plan.ToFetch.Select(file => file.Path.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var folders = files.SelectMany(FoldersOf).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return plan.ToDelete
            .Where(path => folders.Contains(path.Value) || FoldersOf(path.Value).Any(files.Contains))
            .ToHashSet();
    }

    private static IEnumerable<string> FoldersOf(string path)
    {
        for (var end = path.IndexOf('/', StringComparison.Ordinal); end >= 0; end = path.IndexOf('/', end + 1))
        {
            yield return path[..end];
        }
    }

    private async Task<JournalRecovery> RecoverFromAsync(string journalPath, CancellationToken cancellationToken)
    {
        // An earlier attempt, or the process which was still ending, may have finished it.
        if (!File.Exists(journalPath))
        {
            return JournalRecovery.NothingToDo;
        }

        var entries = await ApplyJournal.ReadAsync(journalPath, cancellationToken).ConfigureAwait(false);
        var result = JournalRecovery.NothingToDo;
        if (entries.Count > 0)
        {
            var backup = this.BackupDirectoryOf(entries[0].Sequence!.Value);
            var commit = entries.FirstOrDefault(entry => entry.Step == ApplyStep.Commit);
            if (commit is null)
            {
                this.RollBack(entries, backup);
                result = JournalRecovery.RolledBack;
            }
            else
            {
                await this.RollForwardAsync(entries, commit, backup).ConfigureAwait(false);
                result = JournalRecovery.RolledForward;
            }
        }

        this.Before(ApplyStep.CloseJournal);
        File.Delete(journalPath);
        return result;
    }

    private async ValueTask RollForwardAsync(IReadOnlyList<JournalEntry> entries, JournalEntry commit, string backup)
    {
        if (entries.All(entry => entry.Step != ApplyStep.IndexSaved))
        {
            this.Before(ApplyStep.IndexSaved);
            await this._indexStore.SaveAsync(commit.Index!.ToIndex(), CancellationToken.None).ConfigureAwait(false);
        }

        this.CleanUp(
            backup,
            entries.Where(entry => entry.Step == ApplyStep.Place).Select(entry => Sha256Hash.Parse(entry.Sha256!)),
            entries.Where(entry => entry.Step == ApplyStep.Delete).Select(entry => ManifestPath.Create(entry.Path!)));
    }

    // Undoes the steps from the last to the first. It can run again after another interruption.
    private void RollBack(IReadOnlyList<JournalEntry> entries, string backup)
    {
        var backedUp = entries
            .Where(entry => entry.Step is ApplyStep.Backup or ApplyStep.Delete)
            .Select(entry => ManifestPath.Create(entry.Path!))
            .ToHashSet();
        foreach (var entry in entries.Reverse().Where(entry => entry.Path is not null))
        {
            var path = ManifestPath.Create(entry.Path!);
            var target = SafePath.Ensure(this._layout.Root, path.ToFullPath(this._layout.GameDirectory));
            var saved = SafePath.Ensure(this._layout.Root, path.ToFullPath(backup));
            if (entry.Step == ApplyStep.Place)
            {
                this.Before(ApplyStep.UndoPlace, entry.Path);

                // Once the old file is restored, its backup is gone and the file in the game folder must stay.
                if (!backedUp.Contains(path) || File.Exists(saved))
                {
                    SafePath.DeleteFile(this._layout.Root, target);
                    SafePath.RemoveEmptyParents(this._layout.Root, this._layout.GameDirectory, target);
                }
            }
            else
            {
                this.Before(ApplyStep.UndoBackup, entry.Path);

                // A backup which became a hard link or a link is removed; the next scan fetches the file again.
                if (CacheFile.KeepOwned(this._layout.Root, saved))
                {
                    SafePath.RemoveEmptyTree(this._layout.Root, target);
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Move(saved, target, overwrite: true);
                }
            }
        }

        this.Before(ApplyStep.Cleanup);
        SafePath.DeleteTree(this._layout.Root, backup);
    }

    // Writes the journal lines of a batch with one flush to disk, and only then runs its steps in the same order.
    private void RunInBatches<T>(ApplyJournal journal, IEnumerable<T> items, Action<T, List<PlannedStep>> plan)
    {
        var steps = new List<PlannedStep>();
        foreach (var batch in items.Chunk(this.JournalBatchSize))
        {
            steps.Clear();
            foreach (var item in batch)
            {
                plan(item, steps);
            }

            if (steps.Count == 0)
            {
                continue;
            }

            journal.Write(steps.ConvertAll(step => step.Entry));
            foreach (var step in steps)
            {
                this.Before(step.Entry.Step, step.Entry.Path);
                step.Run();
            }
        }
    }

    private void PlanBackup(
        List<PlannedStep> steps, ApplyStep step, string backup, ManifestPath path, bool removeEmptyParents = false)
    {
        var source = SafePath.Ensure(this._layout.Root, path.ToFullPath(this._layout.GameDirectory));

        // A hard link or a link is only removed. Without an entry, a rollback leaves the path empty, and the next
        // scan fetches the file again.
        if (!File.Exists(source) || !CacheFile.KeepOwned(this._layout.Root, source))
        {
            return;
        }

        steps.Add(new PlannedStep(new JournalEntry(step, Path: path.Value), () =>
        {
            // The folders are checked again: the batch may have been planned a moment ago.
            var from = SafePath.Ensure(this._layout.Root, source);
            var target = SafePath.Ensure(this._layout.Root, path.ToFullPath(backup));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Move(from, target);
            if (removeEmptyParents)
            {
                SafePath.RemoveEmptyParents(this._layout.Root, this._layout.GameDirectory, from);
            }
        }));
    }

    private PlannedStep PlanPlace(ManifestFile file, string stagedPath, bool isLastUse, ProgressCounter installing)
        => new(
            new JournalEntry(ApplyStep.Place, Path: file.Path.Value, Sha256: file.Sha256.ToString()),
            () =>
            {
                this.Place(file, stagedPath, isLastUse);
                installing.Add(1);
            });

    private void Place(ManifestFile file, string stagedPath, bool isLastUse)
    {
        var target = SafePath.Ensure(this._layout.Root, file.Path.ToFullPath(this._layout.GameDirectory));
        var source = SafePath.Ensure(this._layout.Root, stagedPath);

        // An empty folder of the previous version may be where the file belongs.
        SafePath.RemoveEmptyTree(this._layout.Root, target);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        this.ThrowIfNotOwned(file, source);
        if (isLastUse)
        {
            File.Move(source, target);
            return;
        }

        // Several paths share this content, so all but the last one get a copy.
        File.Copy(source, target);
        using var copy = new FileStream(target, FileMode.Open, FileAccess.Write, FileShare.Read);
        copy.Flush(flushToDisk: true);
    }

    // A removed content is staged again by the next download.
    private void ThrowIfNotOwned(ManifestFile file, string stagedPath)
    {
        if (!CacheFile.KeepOwned(this._layout.Root, stagedPath))
        {
            throw new InvalidDataException($"The staged data of '{file.Path}' is missing or is a link.");
        }
    }

    private LocalIndex BuildIndex(UpdatePlan plan)
    {
        var manifest = plan.Target.Manifest;
        var files = new Dictionary<ManifestPath, LocalFileRecord>(manifest.Files.Count);
        foreach (var (path, record) in plan.Unchanged)
        {
            if (manifest.FilesByPath.ContainsKey(path))
            {
                files[path] = record;
            }
        }

        foreach (var file in plan.ToFetch)
        {
            var info = new FileInfo(file.Path.ToFullPath(this._layout.GameDirectory));
            files[file.Path] = new LocalFileRecord(info.Length, info.LastWriteTimeUtc, file.Sha256);
        }

        return new LocalIndex(manifest.Sequence, manifest.Version, plan.Target.PayloadSha256, files);
    }

    private void CleanUp(string backup, IEnumerable<Sha256Hash> staged, IEnumerable<ManifestPath> deleted)
    {
        this.Before(ApplyStep.Cleanup);
        SafePath.DeleteTree(this._layout.Root, backup);
        foreach (var sha256 in staged)
        {
            SafePath.DeleteFile(this._layout.Root, Path.Combine(this._layout.StagedDirectory, sha256.ToString()));
        }

        foreach (var path in deleted)
        {
            SafePath.RemoveEmptyParents(this._layout.Root, this._layout.GameDirectory, path.ToFullPath(this._layout.GameDirectory));
        }
    }

    // Only the content which the manifest names may reach the game folder.
    private async ValueTask VerifyStagedAsync(
        UpdatePlan plan, StagedSet staged, ProgressCounter verifying, CancellationToken cancellationToken)
    {
        var contents = new Dictionary<Sha256Hash, (ManifestFile File, string Path, int Uses)>();
        foreach (var file in plan.ToFetch)
        {
            var expected = Path.GetFullPath(Path.Combine(this._layout.StagedDirectory, file.Sha256.ToString()));
            if (!staged.FullPaths.TryGetValue(file.Path, out var path)
                || !string.Equals(Path.GetFullPath(path), expected, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"The file '{file.Path}' is not staged.");
            }

            contents[file.Sha256] = contents.TryGetValue(file.Sha256, out var content)
                ? content with { Uses = content.Uses + 1 }
                : (file, expected, 1);
        }

        var options = new ParallelOptions { MaxDegreeOfParallelism = VerifyParallelism, CancellationToken = cancellationToken };
        await Parallel.ForEachAsync(contents.Values, options, async (content, token) =>
        {
            this.ThrowIfNotOwned(content.File, content.Path);
            if (await this._hasher.HashFileAsync(content.Path, token).ConfigureAwait(false) != content.File.Sha256)
            {
                throw new InvalidDataException($"The staged data of '{content.File.Path}' is wrong.");
            }

            verifying.Add(content.Uses);
        }).ConfigureAwait(false);
    }

    private string BackupDirectoryOf(long sequence)
        => Path.Combine(this._layout.BackupDirectory, sequence.ToString(CultureInfo.InvariantCulture));

    private void ThrowIfGameRuns()
    {
        var running = this._processDetector.FindRunning(this._layout.GameDirectory);
        if (running.Count > 0)
        {
            throw new GameRunningException(running[0]);
        }
    }

    private void Before(ApplyStep step, string? path = null) => this._faults?.BeforeStep(step, path);

    [LoggerMessage(Level = LogLevel.Information, Message = "The apply journal was recovered: {Result}.")]
    private partial void LogRecovered(JournalRecovery result);

    // A step whose journal line is written together with others, before any of them runs.
    private sealed record PlannedStep(JournalEntry Entry, Action Run);

    // Counts the files of one activity. Files may finish on several threads, and the reports stay in order.
    private sealed class ProgressCounter
    {
        private readonly Lock _lock = new();
        private readonly IProgress<ApplyProgress>? _progress;
        private readonly ApplyActivity _activity;
        private readonly int _total;
        private int _done;
        private int _reported;

        public ProgressCounter(IProgress<ApplyProgress>? progress, ApplyActivity activity, int total)
        {
            this._progress = total > 0 ? progress : null;
            this._activity = activity;
            this._total = total;
            this._progress?.Report(new ApplyProgress(activity, 0, total));
        }

        public void Add(int files)
        {
            lock (this._lock)
            {
                this._done += files;
                if (this._done - this._reported < ProgressInterval && this._done < this._total)
                {
                    return;
                }

                this._reported = this._done;
                this._progress?.Report(new ApplyProgress(this._activity, this._done, this._total));
            }
        }
    }
}
