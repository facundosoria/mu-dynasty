// <copyright file="PublishedSite.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Storage;

using System.Text.Json;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;

/// <summary>Reads the documents which are already published, with the readers of the launcher.</summary>
internal sealed class PublishedSite
{
    private static readonly TimeSpan ClockSkew = TimeSpan.FromHours(24);

    private readonly IObjectStore _store;
    private readonly TrustedKeyRing _roots;

    /// <summary>Initializes a new instance of the <see cref="PublishedSite"/> class.</summary>
    /// <param name="store">The store.</param>
    /// <param name="roots">The root keys.</param>
    public PublishedSite(IObjectStore store, TrustedKeyRing roots)
    {
        this._store = store;
        this._roots = roots;
    }

    /// <summary>The time which a document names as its publication, read without any verification.</summary>
    /// <param name="envelope">The envelope.</param>
    /// <returns>The time, or null when it cannot be read.</returns>
    public static DateTimeOffset? UnverifiedPublicationTime(byte[] envelope)
    {
        try
        {
            using var payload = OpenPayload(envelope);
            return payload.RootElement.GetProperty("publishedAt").GetDateTimeOffset();
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException or KeyNotFoundException)
        {
            return null;
        }
    }

    /// <summary>The packs which an envelope names, read without verification. Only used to keep files.</summary>
    /// <param name="envelope">The envelope.</param>
    /// <returns>The hashes of the packs.</returns>
    public static IReadOnlyList<Sha256Hash> UnverifiedPacks(byte[] envelope)
    {
        try
        {
            using var payload = OpenPayload(envelope);
            return payload.RootElement.GetProperty("packs")
                .EnumerateArray()
                .Select(pack => Sha256Hash.Parse(pack.GetProperty("sha256").GetString()!))
                .ToList();
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException or KeyNotFoundException or ArgumentException)
        {
            // Deleting packs because a document is damaged could break a channel, so the publication stops.
            throw PublisherException.Store($"A published manifest cannot be read: {exception.Message}");
        }
    }

    /// <summary>Reads the published keys document.</summary>
    /// <param name="now">The current time.</param>
    /// <param name="allowExpired">Whether an expired document is accepted, to read its version before replacing it.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The document, or null when none is published.</returns>
    public async Task<VerifiedKeys?> TryReadKeysAsync(DateTimeOffset now, bool allowExpired, CancellationToken cancellationToken)
    {
        var bytes = await this._store.TryGetAsync(SiteLayout.Keys, cancellationToken).ConfigureAwait(false);
        if (bytes is null)
        {
            return null;
        }

        var time = allowExpired && UnverifiedPublicationTime(bytes) is { } published && published < now ? published : now;
        return this.VerifyKeys(bytes, time, 0);
    }

    /// <summary>Verifies a keys envelope as a launcher does.</summary>
    /// <param name="envelope">The envelope.</param>
    /// <param name="now">The current time.</param>
    /// <param name="minimumVersion">The lowest accepted version.</param>
    /// <returns>The document.</returns>
    public VerifiedKeys VerifyKeys(byte[] envelope, DateTimeOffset now, long minimumVersion)
    {
        try
        {
            return KeysReaderFactory.Create(this._roots, new LauncherLimits())
                .Read(envelope, new KeysReadOptions(minimumVersion, now, ClockSkew));
        }
        catch (KeysRejectedException exception)
        {
            throw PublisherException.Signature($"The keys document is rejected ({exception.Reason}): {exception.Detail}");
        }
    }

    /// <summary>Verifies a manifest envelope as a launcher does.</summary>
    /// <param name="envelope">The envelope.</param>
    /// <param name="keys">The keys document.</param>
    /// <param name="channel">The channel.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The manifest.</returns>
    public VerifiedManifest VerifyManifest(byte[] envelope, VerifiedKeys keys, ManifestChannel channel, DateTimeOffset now)
    {
        try
        {
            return ManifestReaderFactory.Create(this._roots, new LauncherLimits())
                .Read(envelope, new ManifestReadOptions(channel, 0, now, ClockSkew), keys);
        }
        catch (ManifestRejectedException exception)
        {
            throw PublisherException.Signature($"The manifest is rejected ({exception.Reason}): {exception.Detail}");
        }
    }

    private static JsonDocument OpenPayload(byte[] envelope)
    {
        using var document = JsonDocument.Parse(envelope);
        return JsonDocument.Parse(document.RootElement.GetProperty("payload").GetBytesFromBase64());
    }
}
