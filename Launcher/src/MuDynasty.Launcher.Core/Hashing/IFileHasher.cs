// <copyright file="IFileHasher.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Hashing;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>Computes SHA-256 hashes.</summary>
public interface IFileHasher
{
    /// <summary>Hashes a file opened with FileShare.Read and a 1 MiB buffer, sequential scan.</summary>
    /// <param name="fullPath">The path of the file.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The hash.</returns>
    ValueTask<Sha256Hash> HashFileAsync(string fullPath, CancellationToken cancellationToken);

    /// <summary>Hashes a stream from its current position to its end.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The hash.</returns>
    ValueTask<Sha256Hash> HashStreamAsync(Stream stream, CancellationToken cancellationToken);
}
