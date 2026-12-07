// <copyright file="PublishedChannel.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Commands;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Publisher.Releases;
using MuDynasty.Launcher.Publisher.Storage;

/// <summary>What a channel has published now.</summary>
/// <param name="Manifest">The verified manifest, or null.</param>
/// <param name="HighestSequence">The highest sequence ever seen in the register or the store.</param>
internal sealed record PublishedChannel(ClientManifest? Manifest, long HighestSequence)
{
    /// <summary>Reads the current manifest of a channel.</summary>
    /// <param name="site">The published documents.</param>
    /// <param name="store">The store.</param>
    /// <param name="keys">The published keys.</param>
    /// <param name="channel">The channel.</param>
    /// <param name="logged">The register of the channel.</param>
    /// <param name="now">The current time.</param>
    /// <param name="discard">Whether a manifest which is no longer accepted is ignored.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>What the channel has published.</returns>
    public static async Task<PublishedChannel> ReadAsync(
        PublishedSite site,
        IObjectStore store,
        VerifiedKeys keys,
        ManifestChannel channel,
        IReadOnlyList<ReleaseEntry> logged,
        DateTimeOffset now,
        bool discard,
        CancellationToken cancellationToken)
    {
        var history = await store.ListKeysAsync(SiteLayout.HistoryPrefix(channel), cancellationToken).ConfigureAwait(false);
        var highest = logged.Select(entry => entry.Sequence)
            .Concat(history.Select(key => SiteLayout.TryParseHistory(channel, key, out var sequence) ? sequence : 0))
            .DefaultIfEmpty(0)
            .Max();
        var envelope = await store.TryGetAsync(SiteLayout.Manifest(channel), cancellationToken).ConfigureAwait(false);
        if (envelope is null || discard)
        {
            return new PublishedChannel(null, highest);
        }

        // An expired manifest is read as of its publication, so that a channel which rested can go on.
        var time = PublishedSite.UnverifiedPublicationTime(envelope) is { } published && published < now ? published : now;
        try
        {
            var manifest = site.VerifyManifest(envelope, keys, channel, time).Manifest;
            return new PublishedChannel(manifest, Math.Max(highest, manifest.Sequence));
        }
        catch (PublisherException exception)
        {
            throw PublisherException.Signature(
                $"{exception.Message}\nThe published {Channels.Name(channel)} manifest is not accepted any more. "
                + "After an incident, publish with --discard-previous: everything is packed again.");
        }
    }
}
