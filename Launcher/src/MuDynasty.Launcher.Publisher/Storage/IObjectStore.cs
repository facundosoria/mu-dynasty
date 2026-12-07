// <copyright file="IObjectStore.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Storage;

/// <summary>The files of the published site. Keys are relative paths with '/'.</summary>
internal interface IObjectStore
{
    /// <summary>Lists the keys which start with a prefix.</summary>
    /// <param name="prefix">The prefix, for example "packs/".</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The keys.</returns>
    ValueTask<IReadOnlySet<string>> ListKeysAsync(string prefix, CancellationToken cancellationToken);

    /// <summary>Reads a file.</summary>
    /// <param name="key">The key.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The content, or null when there is no such file.</returns>
    ValueTask<byte[]?> TryGetAsync(string key, CancellationToken cancellationToken);

    /// <summary>Writes a file as a whole: readers never see a part of it.</summary>
    /// <param name="key">The key.</param>
    /// <param name="content">The content.</param>
    /// <param name="contentType">The media type, for stores which keep it.</param>
    /// <param name="cacheControl">The cache rule, for stores which keep it.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task.</returns>
    ValueTask PutAsync(string key, Stream content, string contentType, string cacheControl, CancellationToken cancellationToken);

    /// <summary>Removes a file, if it exists.</summary>
    /// <param name="key">The key.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task.</returns>
    ValueTask DeleteAsync(string key, CancellationToken cancellationToken);
}
