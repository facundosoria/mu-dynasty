// <copyright file="Hashes.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher;

using System.Security.Cryptography;
using MuDynasty.Launcher.Core.Manifest;

/// <summary>SHA-256 helpers.</summary>
internal static class Hashes
{
    /// <summary>The hash of some bytes.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The hash.</returns>
    public static Sha256Hash Of(ReadOnlySpan<byte> bytes) => Sha256Hash.FromBytes(SHA256.HashData(bytes));

    /// <summary>The hash of a file.</summary>
    /// <param name="path">The file.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The hash and the length.</returns>
    public static async Task<(Sha256Hash Hash, long Length)> OfFileAsync(string path, CancellationToken cancellationToken)
    {
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await using (stream.ConfigureAwait(false))
        {
            var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
            return (Sha256Hash.FromBytes(hash), stream.Length);
        }
    }
}
