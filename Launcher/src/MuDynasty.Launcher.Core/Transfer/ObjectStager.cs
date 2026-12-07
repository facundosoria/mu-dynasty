// <copyright file="ObjectStager.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

using System.Security.Cryptography;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Storage;
using ZstdSharp;

/// <summary>The files of the cache: partial objects, partial packs and verified staged files.</summary>
internal sealed class ObjectStager
{
    private const string PartialSuffix = ".part";
    private const string TemporarySuffix = ".tmp";
    private const int BufferSize = 128 * 1024;

    private readonly InstallLayout _layout;
    private readonly IFileHasher _hasher;

    /// <summary>Initializes a new instance of the <see cref="ObjectStager"/> class.</summary>
    /// <param name="layout">The installation folders.</param>
    /// <param name="hasher">The hasher.</param>
    public ObjectStager(InstallLayout layout, IFileHasher hasher)
    {
        this._layout = layout;
        this._hasher = hasher;
    }

    /// <summary>Gets the partial file of a stored object.</summary>
    /// <param name="job">The object.</param>
    /// <returns>The checked path.</returns>
    public string PartPath(ObjectJob job) => this.Checked(Path.Combine(this._layout.ObjectsDirectory, job.Stored.PackedSha256 + PartialSuffix));

    /// <summary>Gets the partial file of a whole pack.</summary>
    /// <param name="pack">The pack.</param>
    /// <returns>The checked path.</returns>
    public string PackPath(Sha256Hash pack) => this.Checked(Path.Combine(this._layout.PacksDirectory, pack + PartialSuffix));

    /// <summary>Gets the staged file of a content.</summary>
    /// <param name="sha256">The content.</param>
    /// <returns>The checked path.</returns>
    public string StagedPath(Sha256Hash sha256) => this.Checked(Path.Combine(this._layout.StagedDirectory, sha256.ToString()));

    /// <summary>Creates a file of the cache anew.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The empty file.</returns>
    public FileStream Create(string path) => CacheFile.CreateNew(this._layout.Root, path);

    /// <summary>Opens a partial file to continue it; a hard link or a link is replaced by an empty file.</summary>
    /// <param name="path">The partial file.</param>
    /// <returns>The file.</returns>
    public FileStream OpenToContinue(string path) => CacheFile.OpenToContinue(this._layout.Root, path);

    /// <summary>
    /// Gets the length of a partial file and removes one which is longer than possible, a hard link or a link.
    /// </summary>
    /// <param name="path">The partial file.</param>
    /// <param name="maxLength">The complete length.</param>
    /// <returns>The usable length.</returns>
    public long UsableLength(string path, long maxLength)
    {
        if (!CacheFile.KeepOwned(this._layout.Root, path))
        {
            return 0;
        }

        var info = new FileInfo(path);
        if (info.Length <= maxLength)
        {
            return info.Length;
        }

        this.Delete(path);
        return 0;
    }

    /// <summary>Deletes a file of the cache.</summary>
    /// <param name="path">The file.</param>
    public void Delete(string path) => SafePath.DeleteFile(this._layout.Root, path);

    /// <summary>Checks an already staged file, and removes it if it is wrong.</summary>
    /// <param name="file">The expected content.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether the content is staged.</returns>
    public async ValueTask<bool> IsStagedAsync(ManifestFile file, CancellationToken cancellationToken)
    {
        var path = this.StagedPath(file.Sha256);
        if (!CacheFile.KeepOwned(this._layout.Root, path))
        {
            return false;
        }

        var info = new FileInfo(path);
        if (info.Length == file.Size && await this._hasher.HashFileAsync(path, cancellationToken).ConfigureAwait(false) == file.Sha256)
        {
            return true;
        }

        this.Delete(path);
        return false;
    }

    /// <summary>Verifies a complete partial object and writes its contents to the staged folder.</summary>
    /// <param name="job">The object.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    /// <exception cref="ObjectCorruptException">The downloaded bytes are wrong; another download may help.</exception>
    /// <exception cref="ObjectUnavailableException">
    /// The bytes are the published ones, but they do not give the file; no mirror can help.
    /// </exception>
    public async ValueTask StageAsync(ObjectJob job, CancellationToken cancellationToken)
    {
        var part = this.PartPath(job);
        if (await this._hasher.HashFileAsync(part, cancellationToken).ConfigureAwait(false) != job.Stored.PackedSha256)
        {
            this.Delete(part);
            throw new ObjectCorruptException(job.File.Path.Value);
        }

        foreach (var output in job.Outputs)
        {
            var target = this.StagedPath(output.Sha256);
            var temporary = this.Checked(target + TemporarySuffix);
            try
            {
                await this.UnpackAsync(output, part, temporary, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is InvalidDataException or ZstdException or EndOfStreamException)
            {
                this.Delete(temporary);
                this.Delete(part);
                throw new ObjectUnavailableException(output, exception);
            }

            File.Move(temporary, target, overwrite: true);
        }

        this.Delete(part);
        job.IsStaged = true;
    }

    // Never writes more than the size of the manifest, whatever the compressed data expands to.
    private static async Task CopyCappedAsync(ManifestFile file, Stream content, Stream output, CancellationToken cancellationToken)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[BufferSize];
        long total = 0;
        int read;
        while ((read = await content.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            total += read;
            if (total > file.Size)
            {
                throw new InvalidDataException($"The data of '{file.Path}' expands beyond its size.");
            }

            hash.AppendData(buffer, 0, read);
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
        }

        if (total != file.Size || Sha256Hash.FromBytes(hash.GetHashAndReset()) != file.Sha256)
        {
            throw new InvalidDataException($"The data of '{file.Path}' does not give the file.");
        }
    }

    private async Task UnpackAsync(ManifestFile file, string source, string target, CancellationToken cancellationToken)
    {
        var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, useAsync: true);
        await using (input.ConfigureAwait(false))
        {
            var content = file.Object.Encoding == ObjectEncoding.Zstd ? new DecompressionStream(input) : (Stream)input;
            await using (content.ConfigureAwait(false))
            {
                var output = CacheFile.CreateNew(this._layout.Root, target, FileShare.None, BufferSize, FileOptions.Asynchronous);
                await using (output.ConfigureAwait(false))
                {
                    await CopyCappedAsync(file, content, output, cancellationToken).ConfigureAwait(false);

                    // A committed update must not lose the content in a power cut.
                    output.Flush(flushToDisk: true);
                }
            }
        }
    }

    private string Checked(string path) => SafePath.Ensure(this._layout.Root, path);
}
