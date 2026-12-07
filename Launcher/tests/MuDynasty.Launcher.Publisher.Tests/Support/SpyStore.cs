// <copyright file="SpyStore.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Support;

using MuDynasty.Launcher.Publisher.Storage;

/// <summary>A folder store which records the order of the writes.</summary>
internal sealed class SpyStore : IObjectStore
{
    private readonly LocalFolderObjectStore _inner;
    private readonly IList<(string Key, string ContentType, string CacheControl)> _writes;

    /// <summary>Initializes a new instance of the <see cref="SpyStore"/> class.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="writes">Where the writes are recorded.</param>
    public SpyStore(string folder, IList<(string Key, string ContentType, string CacheControl)> writes)
    {
        this._inner = new LocalFolderObjectStore(folder);
        this._writes = writes;
    }

    /// <inheritdoc />
    public ValueTask<IReadOnlySet<string>> ListKeysAsync(string prefix, CancellationToken cancellationToken)
        => this._inner.ListKeysAsync(prefix, cancellationToken);

    /// <inheritdoc />
    public ValueTask<byte[]?> TryGetAsync(string key, CancellationToken cancellationToken)
        => this._inner.TryGetAsync(key, cancellationToken);

    /// <inheritdoc />
    public ValueTask PutAsync(string key, Stream content, string contentType, string cacheControl, CancellationToken cancellationToken)
    {
        this._writes.Add((key, contentType, cacheControl));
        return this._inner.PutAsync(key, content, contentType, cacheControl, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask DeleteAsync(string key, CancellationToken cancellationToken) => this._inner.DeleteAsync(key, cancellationToken);
}
