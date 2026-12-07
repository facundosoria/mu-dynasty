// <copyright file="AtomicFile.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

/// <summary>Replaces a file so that a reader sees either the old or the new content.</summary>
internal static class AtomicFile
{
    private const string TemporarySuffix = ".tmp";

    /// <summary>Writes a temporary file, flushes it to disk and renames it over the target.</summary>
    /// <param name="root">The install root.</param>
    /// <param name="path">The target file.</param>
    /// <param name="content">The new content.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    public static async ValueTask WriteAsync(string root, string path, ReadOnlyMemory<byte> content, CancellationToken cancellationToken)
    {
        var target = SafePath.Ensure(root, path);
        var temporary = SafePath.Ensure(root, target + TemporarySuffix);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);

        var stream = CacheFile.CreateNew(root, temporary, FileShare.None, bufferSize: 4096);
        await using (stream.ConfigureAwait(false))
        {
            await stream.WriteAsync(content, cancellationToken).ConfigureAwait(false);
            stream.Flush(flushToDisk: true);
        }

        File.Move(temporary, target, overwrite: true);
    }
}
