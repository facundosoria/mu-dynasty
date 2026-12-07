// <copyright file="ApplyJournal.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Apply;

using System.Text.Json;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Storage;

/// <summary>The journal file: one JSON line per step, flushed to disk before the step happens.</summary>
internal sealed class ApplyJournal : IDisposable
{
    private const byte LineEnd = (byte)'\n';

    private readonly FileStream _stream;

    private ApplyJournal(FileStream stream)
    {
        this._stream = stream;
    }

    /// <summary>Starts a new journal.</summary>
    /// <param name="path">The checked journal path.</param>
    /// <returns>The journal.</returns>
    public static ApplyJournal Create(string path)
        => new(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, bufferSize: 0));

    /// <summary>
    /// Reads the entries up to the first line which is incomplete or invalid. Its step never happened, because
    /// a step only starts after its line is on disk.
    /// </summary>
    /// <param name="path">The checked journal path.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The entries; the first one, if any, is <see cref="ApplyStep.Begin"/>.</returns>
    public static async Task<IReadOnlyList<JournalEntry>> ReadAsync(string path, CancellationToken cancellationToken)
    {
        // Not shared for writing: the journal of an apply which is still running in another process stays closed.
        byte[] bytes;
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, bufferSize: 0, useAsync: true);
        await using (stream.ConfigureAwait(false))
        {
            bytes = new byte[stream.Length];
            await stream.ReadExactlyAsync(bytes, cancellationToken).ConfigureAwait(false);
        }

        var entries = new List<JournalEntry>();
        var start = 0;
        int end;
        while ((end = Array.IndexOf(bytes, LineEnd, start)) >= 0)
        {
            JournalEntry? entry;
            try
            {
                entry = JsonSerializer.Deserialize(bytes.AsSpan(start, end - start), ApplyJsonContext.Default.JournalEntry);
            }
            catch (JsonException)
            {
                break;
            }

            if (entry is null || !IsValid(entry, isFirst: entries.Count == 0))
            {
                break;
            }

            entries.Add(entry);
            start = end + 1;
        }

        return entries;
    }

    /// <summary>Writes a line and flushes it to disk.</summary>
    /// <param name="entry">The entry.</param>
    public void Write(JournalEntry entry) => this.Write([entry]);

    /// <summary>
    /// Writes the lines of several steps and flushes them to disk once. A cut may leave only the first lines, and
    /// none of the steps may start before this returns.
    /// </summary>
    /// <param name="entries">The entries, in the order of their steps.</param>
    public void Write(IReadOnlyList<JournalEntry> entries)
    {
        using var lines = new MemoryStream();
        foreach (var entry in entries)
        {
            JsonSerializer.Serialize(lines, entry, ApplyJsonContext.Default.JournalEntry);
            lines.WriteByte(LineEnd);
        }

        this._stream.Write(lines.GetBuffer().AsSpan(0, (int)lines.Length));
        this._stream.Flush(flushToDisk: true);
    }

    /// <inheritdoc />
    public void Dispose() => this._stream.Dispose();

    // Paths are checked like those of a manifest, so a changed journal cannot name files elsewhere.
    private static bool IsValid(JournalEntry entry, bool isFirst)
    {
        if (isFirst != (entry.Step == ApplyStep.Begin))
        {
            return false;
        }

        return entry.Step switch
        {
            ApplyStep.Begin => entry.Sequence is >= 0 && entry.Path is null,
            ApplyStep.Backup or ApplyStep.Delete => ManifestPath.TryCreate(entry.Path, out _, out _),
            ApplyStep.Place => ManifestPath.TryCreate(entry.Path, out _, out _) && Sha256Hash.TryParse(entry.Sha256, out _),
            ApplyStep.Commit => entry.Path is null && entry.Index is not null && IsReadable(entry.Index),
            ApplyStep.IndexSaved or ApplyStep.End => entry.Path is null,
            _ => false,
        };
    }

    private static bool IsReadable(LocalIndexDocument index)
    {
        try
        {
            _ = index.ToIndex();
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
