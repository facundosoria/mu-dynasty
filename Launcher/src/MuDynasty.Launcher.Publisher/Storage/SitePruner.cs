// <copyright file="SitePruner.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Storage;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>
/// Removes what the site no longer needs. A pack stays while the current or the previous manifest of a
/// channel names it, because a launcher may still hold the previous one while the site is deployed.
/// </summary>
internal static class SitePruner
{
    private const int KeptGenerations = 2;

    /// <summary>Removes old packs and old manifests.</summary>
    /// <param name="store">The store.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>How many files were removed.</returns>
    public static async Task<int> PruneAsync(IObjectStore store, CancellationToken cancellationToken)
    {
        var kept = new HashSet<string>(StringComparer.Ordinal);
        var removed = new List<string>();
        foreach (var channel in Channels.All)
        {
            var keys = await store.ListKeysAsync(SiteLayout.HistoryPrefix(channel), cancellationToken).ConfigureAwait(false);
            var history = keys
                .Select(key => SiteLayout.TryParseHistory(channel, key, out var sequence) ? (Key: key, Sequence: sequence) : default)
                .Where(item => item.Key is not null)
                .OrderByDescending(item => item.Sequence)
                .Select(item => item.Key)
                .ToList();
            removed.AddRange(history.Skip(SiteLayout.HistoryLength));

            foreach (var key in history.Take(KeptGenerations).Prepend(SiteLayout.Manifest(channel)))
            {
                if (await store.TryGetAsync(key, cancellationToken).ConfigureAwait(false) is { } envelope)
                {
                    kept.UnionWith(PublishedSite.UnverifiedPacks(envelope).Select(SiteLayout.Pack));
                }
            }
        }

        var packs = await store.ListKeysAsync(SiteLayout.PackPrefix, cancellationToken).ConfigureAwait(false);
        removed.AddRange(packs.Where(key => !kept.Contains(key)));
        foreach (var key in removed)
        {
            await store.DeleteAsync(key, cancellationToken).ConfigureAwait(false);
        }

        return removed.Count;
    }

    /// <summary>
    /// The packs of the current manifest of a channel which the store lacks. Deploying such a folder would
    /// break that channel.
    /// </summary>
    /// <param name="store">The store.</param>
    /// <param name="channel">The channel.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The missing packs.</returns>
    public static async Task<IReadOnlyList<Sha256Hash>> MissingPacksAsync(
        IObjectStore store,
        ManifestChannel channel,
        CancellationToken cancellationToken)
    {
        var envelope = await store.TryGetAsync(SiteLayout.Manifest(channel), cancellationToken).ConfigureAwait(false);
        if (envelope is null)
        {
            return [];
        }

        var packs = await store.ListKeysAsync(SiteLayout.PackPrefix, cancellationToken).ConfigureAwait(false);
        return [.. PublishedSite.UnverifiedPacks(envelope).Where(hash => !packs.Contains(SiteLayout.Pack(hash)))];
    }
}
