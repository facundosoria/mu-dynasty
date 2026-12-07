// <copyright file="SiteLayout.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Storage;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>The keys of the published site and the limits of the free Pages plan.</summary>
internal static class SiteLayout
{
    /// <summary>The key of the publishing keys document.</summary>
    public const string Keys = "manifests/keys.json";

    /// <summary>The prefix of the packs.</summary>
    public const string PackPrefix = "packs/";

    /// <summary>The key of the cache rules.</summary>
    public const string Headers = "_headers";

    /// <summary>The page of missing files. Without it, Pages answers 200 with the start page.</summary>
    public const string NotFoundPage = "404.html";

    /// <summary>How many manifests of a channel stay on the site.</summary>
    public const int HistoryLength = 20;

    /// <summary>The most files a Pages site may have on the free plan.</summary>
    public const int MaxSiteFiles = 20_000;

    /// <summary>The largest file of a Pages site on the free plan.</summary>
    public const long MaxSiteFileBytes = 25L * 1024 * 1024;

    /// <summary>The media type of the documents.</summary>
    public const string JsonContentType = "application/json";

    /// <summary>The media type of the packs.</summary>
    public const string BinaryContentType = "application/octet-stream";

    /// <summary>The cache rule of documents which change.</summary>
    public const string ShortCache = "public, max-age=60";

    /// <summary>The cache rule of files named by their hash.</summary>
    public const string ImmutableCache = "public, max-age=31536000, immutable";

    private const string HeadersText =
        "/packs/*\r\n  Cache-Control: " + ImmutableCache + "\r\n  Content-Type: " + BinaryContentType + "\r\n"
        + "/manifests/*\r\n  Cache-Control: " + ShortCache + "\r\n  Content-Type: " + JsonContentType + "\r\n";

    private const string NotFoundText = "<!doctype html><meta charset=\"utf-8\"><title>404</title><p>Not found.</p>\r\n";

    /// <summary>Gets the content of the cache rules.</summary>
    public static ReadOnlyMemory<byte> HeadersContent { get; } = Encoding.ASCII.GetBytes(HeadersText);

    /// <summary>Gets the content of the page of missing files.</summary>
    public static ReadOnlyMemory<byte> NotFoundContent { get; } = Encoding.ASCII.GetBytes(NotFoundText);

    /// <summary>Whether a file belongs to the site. Anything else is never deployed.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether the key is a document, a pack, the cache rules or the page of missing files.</returns>
    public static bool IsSiteFile(string key)
        => key is Keys or Headers or NotFoundPage
            || Channels.All.Any(channel => key == Manifest(channel)
                || (TryParseHistory(channel, key, out var sequence) && key == History(channel, sequence)))
            || (key.StartsWith(PackPrefix, StringComparison.Ordinal) && Sha256Hash.TryParse(key[PackPrefix.Length..], out _));

    /// <summary>The key of a pack.</summary>
    /// <param name="hash">The hash of the pack.</param>
    /// <returns>The key.</returns>
    public static string Pack(Sha256Hash hash) => PackPrefix + hash;

    /// <summary>The key of the current manifest of a channel.</summary>
    /// <param name="channel">The channel.</param>
    /// <returns>The key.</returns>
    public static string Manifest(ManifestChannel channel) => $"manifests/{Channels.Name(channel)}.json";

    /// <summary>The prefix of the manifest history of a channel.</summary>
    /// <param name="channel">The channel.</param>
    /// <returns>The prefix.</returns>
    public static string HistoryPrefix(ManifestChannel channel) => $"manifests/{Channels.Name(channel)}/";

    /// <summary>The key of one manifest of the history.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="sequence">The sequence of the manifest.</param>
    /// <returns>The key.</returns>
    public static string History(ManifestChannel channel, long sequence) => $"{HistoryPrefix(channel)}{sequence}.json";

    /// <summary>The sequence of a history key.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="key">The key.</param>
    /// <param name="sequence">The sequence.</param>
    /// <returns>Whether the key belongs to the history of the channel.</returns>
    public static bool TryParseHistory(ManifestChannel channel, string key, out long sequence)
    {
        sequence = 0;
        var prefix = HistoryPrefix(channel);
        return key.StartsWith(prefix, StringComparison.Ordinal)
            && key.EndsWith(".json", StringComparison.Ordinal)
            && long.TryParse(key[prefix.Length..^5], NumberStyles.None, CultureInfo.InvariantCulture, out sequence);
    }

    /// <summary>Writes the cache rules and the page of missing files.</summary>
    /// <param name="store">The store.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task.</returns>
    public static async Task WriteStaticFilesAsync(IObjectStore store, CancellationToken cancellationToken)
    {
        await PutBytesAsync(store, Headers, HeadersContent.ToArray(), "text/plain", ShortCache, cancellationToken)
            .ConfigureAwait(false);
        await PutBytesAsync(store, NotFoundPage, NotFoundContent.ToArray(), "text/html", ShortCache, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Writes a document.</summary>
    /// <param name="store">The store.</param>
    /// <param name="key">The key.</param>
    /// <param name="content">The content.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task.</returns>
    public static Task PutDocumentAsync(IObjectStore store, string key, byte[] content, CancellationToken cancellationToken)
        => PutBytesAsync(store, key, content, JsonContentType, ShortCache, cancellationToken);

    /// <summary>Writes bytes with their media type and cache rule.</summary>
    /// <param name="store">The store.</param>
    /// <param name="key">The key.</param>
    /// <param name="content">The content.</param>
    /// <param name="contentType">The media type.</param>
    /// <param name="cacheControl">The cache rule.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task.</returns>
    public static async Task PutBytesAsync(
        IObjectStore store,
        string key,
        byte[] content,
        string contentType,
        string cacheControl,
        CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream(content, writable: false);
        await store.PutAsync(key, stream, contentType, cacheControl, cancellationToken).ConfigureAwait(false);
    }
}
