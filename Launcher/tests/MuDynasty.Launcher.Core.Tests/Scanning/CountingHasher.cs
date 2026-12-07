// <copyright file="CountingHasher.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Scanning;

using System.Collections.Concurrent;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Manifest;

/// <summary>Remembers which files were hashed.</summary>
internal sealed class CountingHasher : IFileHasher
{
    private readonly FileHasher _inner = new();

    /// <summary>Gets the names of the hashed files.</summary>
    public ConcurrentBag<string> Hashed { get; } = [];

    /// <inheritdoc />
    public ValueTask<Sha256Hash> HashFileAsync(string fullPath, CancellationToken cancellationToken)
    {
        this.Hashed.Add(Path.GetFileName(fullPath));
        return this._inner.HashFileAsync(fullPath, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<Sha256Hash> HashStreamAsync(Stream stream, CancellationToken cancellationToken)
        => this._inner.HashStreamAsync(stream, cancellationToken);
}
