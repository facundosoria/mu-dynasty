// <copyright file="ObjectPacker.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Objects;

using System.Collections.Concurrent;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Publisher.Building;
using MuDynasty.Launcher.Publisher.Storage;
using ZstdSharp;

/// <summary>
/// Stores each file on its own, as zstd or as is, and groups the stored objects into packs. Files which
/// did not change keep their range of an older pack.
/// </summary>
internal sealed class ObjectPacker
{
    /// <summary>The largest pack.</summary>
    public const int MaxPackBytes = 24 * 1024 * 1024;

    /// <summary>The most packs a manifest may list.</summary>
    public const int MaxPacks = 900;

    /// <summary>The share of live pack bytes below which everything is packed again.</summary>
    public const double MinLiveShare = 0.6;

    private const int ZstdLevel = 19;

    // Compression is only kept when it saves at least five percent.
    private const double MaxPackedShare = 0.95;

    private readonly IObjectStore _store;
    private readonly bool _dryRun;
    private readonly HashSet<string> _added = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="ObjectPacker"/> class.</summary>
    /// <param name="store">The store.</param>
    /// <param name="dryRun">Whether nothing is written.</param>
    public ObjectPacker(IObjectStore store, bool dryRun)
    {
        this._store = store;
        this._dryRun = dryRun;
    }

    /// <summary>Packs the files and writes the new packs to the store.</summary>
    /// <param name="files">The files, ordered by path.</param>
    /// <param name="previous">The manifest of the channel which is published now, or null.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The packs.</returns>
    public async Task<PackResult> PackAsync(IReadOnlyList<PreparedFile> files, ClientManifest? previous, CancellationToken cancellationToken)
    {
        var existing = await this._store.ListKeysAsync(SiteLayout.PackPrefix, cancellationToken).ConfigureAwait(false);
        var reusable = previous is null
            ? []
            : await this.FindReusableAsync(previous, files, existing, cancellationToken).ConfigureAwait(false);
        var result = await this.BuildAsync(files, reusable, previous, existing, cancellationToken).ConfigureAwait(false);
        if (reusable.Count == 0 || (LiveShare(result) >= MinLiveShare && result.Packs.Count <= MaxPacks))
        {
            return result;
        }

        // The packs written above which are no longer used are removed when the site is pruned.
        var all = await this.BuildAsync(files, [], null, existing, cancellationToken).ConfigureAwait(false);
        return all with { Compacted = true };
    }

    /// <summary>
    /// Removes the packs which this packer added to the store. A pack which was there before, even one which
    /// had to be written again, stays.
    /// </summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task.</returns>
    public async Task RemoveAddedAsync(CancellationToken cancellationToken)
    {
        foreach (var key in this._added)
        {
            await this._store.DeleteAsync(key, cancellationToken).ConfigureAwait(false);
        }

        this._added.Clear();
    }

    private static double LiveShare(PackResult result)
    {
        var live = result.Files.Select(file => file.Object).Distinct().Sum(stored => stored.PackedSize);
        return (double)live / result.Packs.Sum(pack => pack.Size);
    }

    private static (byte[] Data, ObjectEncoding Encoding) Compress(byte[] content, ConcurrentBag<Compressor> compressors)
    {
        if (content.Length == 0)
        {
            return (content, ObjectEncoding.Identity);
        }

        if (!compressors.TryTake(out var compressor))
        {
            compressor = new Compressor(ZstdLevel);
        }

        var packed = compressor.Wrap(content).ToArray();
        compressors.Add(compressor);
        return packed.Length <= content.Length * MaxPackedShare ? (packed, ObjectEncoding.Zstd) : (content, ObjectEncoding.Identity);
    }

    private async Task<Dictionary<(Sha256Hash Hash, long Size), ManifestObject>> FindReusableAsync(
        ClientManifest previous,
        IReadOnlyList<PreparedFile> files,
        IReadOnlySet<string> existing,
        CancellationToken cancellationToken)
    {
        var wanted = files.Select(file => (file.Sha256, file.Size)).ToHashSet();
        var candidates = previous.Files.Where(file => wanted.Contains((file.Sha256, file.Size))).ToList();
        var intact = new HashSet<Sha256Hash>();
        var sizes = previous.Packs.ToDictionary(pack => pack.Sha256, pack => pack.Size);
        foreach (var hash in candidates.Select(file => file.Object.Pack).Distinct())
        {
            if (!existing.Contains(SiteLayout.Pack(hash)))
            {
                continue;
            }

            // A damaged pack of the folder would reach every new player, so it is read before it is kept.
            var bytes = await this._store.TryGetAsync(SiteLayout.Pack(hash), cancellationToken).ConfigureAwait(false);
            if (bytes is not null && bytes.Length == sizes[hash] && Hashes.Of(bytes) == hash)
            {
                intact.Add(hash);
            }
        }

        var reusable = new Dictionary<(Sha256Hash Hash, long Size), ManifestObject>();
        foreach (var file in candidates.Where(file => intact.Contains(file.Object.Pack)))
        {
            reusable.TryAdd((file.Sha256, file.Size), file.Object);
        }

        return reusable;
    }

    private async Task<PackResult> BuildAsync(
        IReadOnlyList<PreparedFile> files,
        Dictionary<(Sha256Hash Hash, long Size), ManifestObject> reusable,
        ClientManifest? previous,
        IReadOnlySet<string> existing,
        CancellationToken cancellationToken)
    {
        var objects = new Dictionary<(Sha256Hash Hash, long Size), ManifestObject>(reusable);
        var pending = files
            .Where(file => file.Size > 0 && !objects.ContainsKey((file.Sha256, file.Size)))
            .DistinctBy(file => (file.Sha256, file.Size))
            .ToList();

        var newPacks = new List<ManifestPack>();
        var written = new List<ManifestPack>();
        long uploaded = 0;
        using var buffer = new MemoryStream(MaxPackBytes);
        var buffered = new List<(PreparedFile File, long Offset, int Length, Sha256Hash Hash, ObjectEncoding Encoding)>();
        var compressors = new ConcurrentBag<Compressor>();

        async Task FlushAsync()
        {
            if (buffered.Count == 0)
            {
                return;
            }

            var bytes = buffer.ToArray();
            var hash = Hashes.Of(bytes);
            var pack = new ManifestPack(hash, bytes.Length);
            newPacks.Add(pack);
            var key = SiteLayout.Pack(hash);
            var stored = existing.Contains(key) ? await this._store.TryGetAsync(key, cancellationToken).ConfigureAwait(false) : null;
            if (stored is null || Hashes.Of(stored) != hash)
            {
                written.Add(pack);
                uploaded += bytes.Length;
                if (!this._dryRun)
                {
                    if (!existing.Contains(key))
                    {
                        // Noted before the write, so that a write which half succeeds is removed too.
                        this._added.Add(key);
                    }

                    await SiteLayout.PutBytesAsync(
                        this._store, key, bytes, SiteLayout.BinaryContentType, SiteLayout.ImmutableCache, cancellationToken)
                        .ConfigureAwait(false);
                }
            }

            foreach (var item in buffered)
            {
                objects[(item.File.Sha256, item.File.Size)] = new ManifestObject(hash, item.Offset, item.Length, item.Hash, item.Encoding);
            }

            buffered.Clear();
            buffer.SetLength(0);
        }

        try
        {
            // Files are compressed in parallel, one thread each, and added to the packs in path order.
            foreach (var batch in pending.Chunk(Environment.ProcessorCount))
            {
                var compressed = await Task.WhenAll(batch.Select(file => Task.Run(
                    async () =>
                    {
                        var content = await file.Source.ReadAsync(cancellationToken).ConfigureAwait(false);
                        if (content.Length != file.Size || Hashes.Of(content) != file.Sha256)
                        {
                            throw PublisherException.Store($"{file.Path} changed while it was being published.");
                        }

                        var (data, encoding) = Compress(content, compressors);
                        return (File: file, Data: data, Hash: encoding == ObjectEncoding.Identity ? file.Sha256 : Hashes.Of(data), Encoding: encoding);
                    },
                    cancellationToken))).ConfigureAwait(false);

                foreach (var item in compressed)
                {
                    if (item.Data.Length > MaxPackBytes)
                    {
                        throw PublisherException.Rejected($"{item.File.Path} is larger than 24 MiB after compression and fits in no pack.");
                    }

                    if (buffer.Length + item.Data.Length > MaxPackBytes)
                    {
                        await FlushAsync().ConfigureAwait(false);
                    }

                    buffered.Add((item.File, buffer.Length, item.Data.Length, item.Hash, item.Encoding));
                    await buffer.WriteAsync(item.Data, cancellationToken).ConfigureAwait(false);
                }
            }

            await FlushAsync().ConfigureAwait(false);
        }
        finally
        {
            foreach (var compressor in compressors)
            {
                compressor.Dispose();
            }
        }

        var sizes = (previous?.Packs ?? []).Concat(newPacks).DistinctBy(pack => pack.Sha256).ToDictionary(pack => pack.Sha256);
        var packed = new List<PackedFile>(files.Count);
        var used = new List<ManifestPack>();
        var seen = new HashSet<Sha256Hash>();
        foreach (var file in files.Where(file => file.Size > 0))
        {
            var stored = objects[(file.Sha256, file.Size)];
            if (seen.Add(stored.Pack))
            {
                used.Add(sizes[stored.Pack]);
            }
        }

        if (used.Count == 0)
        {
            throw PublisherException.Rejected("Every published file is empty.");
        }

        // An empty file occupies no bytes: it keeps its published place while that pack is still in use,
        // and points to the start of the first pack otherwise.
        var reused = 0;
        foreach (var file in files)
        {
            var kept = objects.GetValueOrDefault((file.Sha256, file.Size));
            var stored = kept is not null && (file.Size > 0 || seen.Contains(kept.Pack))
                ? kept
                : new ManifestObject(used[0].Sha256, 0, 0, file.Sha256, ObjectEncoding.Identity);
            packed.Add(new PackedFile(file, stored));
            reused += reusable.ContainsKey((file.Sha256, file.Size)) ? 1 : 0;
        }

        return new PackResult(packed, used, written, uploaded, reused, Compacted: false);
    }
}
