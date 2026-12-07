// <copyright file="FileHasher.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Hashing;

using System.Buffers;
using System.Security.Cryptography;
using MuDynasty.Launcher.Core.Manifest;

/// <summary>The default <see cref="IFileHasher"/>.</summary>
internal sealed class FileHasher : IFileHasher
{
    private const int BufferSize = 1024 * 1024;

    /// <inheritdoc />
    public async ValueTask<Sha256Hash> HashFileAsync(string fullPath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(fullPath);
        var options = new FileStreamOptions
        {
            Mode = FileMode.Open,
            Access = FileAccess.Read,
            Share = FileShare.Read,
            BufferSize = 0,
            Options = FileOptions.Asynchronous | FileOptions.SequentialScan,
        };
        var stream = new FileStream(fullPath, options);
        await using (stream.ConfigureAwait(false))
        {
            return await this.HashStreamAsync(stream, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Sha256Hash> HashStreamAsync(Stream stream, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
        try
        {
            int read;
            while ((read = await stream.ReadAsync(buffer.AsMemory(0, BufferSize), cancellationToken).ConfigureAwait(false)) > 0)
            {
                hash.AppendData(buffer, 0, read);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        return Sha256Hash.FromBytes(hash.GetHashAndReset());
    }
}
