// <copyright file="AuditCommand.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Commands;

using System.CommandLine;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Publisher.Releases;
using MuDynasty.Launcher.Publisher.Storage;

/// <summary>
/// <c>mud-publish audit</c>: compares the published site with the release register. A document which the
/// register does not know means that someone else signed it.
/// </summary>
internal static class AuditCommand
{
    // How far above the newest registered sequence the history of a web site is probed.
    private const int ProbedBeyondRegister = 10;

    /// <summary>Creates the command.</summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The command.</returns>
    public static Command Create(PublisherEnvironment environment)
    {
        var site = CommandLine.Required("--site", "The published site: its address (https://<project>.pages.dev/) or a folder.");
        var releases = CommandLine.Optional("--releases", $"The release register folder. Default: {ReleaseLog.DefaultFolder}.");
        var command = new Command("audit", "Checks that everything published is in the release register.") { site, releases };
        return command.WithAction(environment, (result, cancellationToken) => RunAsync(
            environment,
            result.GetRequiredValue(site),
            environment.Resolve(result.GetValue(releases) ?? ReleaseLog.DefaultFolder),
            cancellationToken));
    }

    private static async Task RunAsync(
        PublisherEnvironment environment,
        string site,
        string releases,
        CancellationToken cancellationToken)
    {
        var findings = new List<string>();
        var warnings = new List<string>();
        var checkedDocuments = 0;

        async Task<byte[]?> ReadAsync(string key)
        {
            var location = SiteReader.IsWebAddress(site)
                ? site.TrimEnd('/') + "/" + key
                : Path.Combine(environment.Resolve(site), key);
            var bytes = await SiteReader.TryReadAsync(environment, location, cancellationToken).ConfigureAwait(false);
            checkedDocuments += bytes is null ? 0 : 1;
            return bytes;
        }

        var keysLog = ReleaseLog.ForKeys(releases).Read();
        var keys = await ReadAsync(SiteLayout.Keys).ConfigureAwait(false);
        if (keys is null)
        {
            findings.Add($"{SiteLayout.Keys} is missing from the site.");
        }
        else
        {
            CheckCurrent(SiteLayout.Keys, keys, keysLog, findings, warnings);
        }

        foreach (var channel in Channels.All)
        {
            var log = ReleaseLog.ForChannel(releases, channel).Read();
            var current = await ReadAsync(SiteLayout.Manifest(channel)).ConfigureAwait(false);
            if (current is not null)
            {
                CheckCurrent(SiteLayout.Manifest(channel), current, log, findings, warnings);
            }
            else if (log.Count > 0)
            {
                findings.Add($"{SiteLayout.Manifest(channel)} is registered but missing from the site.");
            }

            foreach (var sequence in await SequencesAsync(environment, site, channel, log, cancellationToken).ConfigureAwait(false))
            {
                var key = SiteLayout.History(channel, sequence);
                if (await ReadAsync(key).ConfigureAwait(false) is not { } envelope)
                {
                    continue;
                }

                var hash = Hashes.Of(envelope).ToString();
                if (!log.Any(entry => entry.Sequence == sequence && entry.EnvelopeSha256 == hash))
                {
                    findings.Add($"{key} is not in the register (SHA-256 {hash}).");
                }
            }
        }

        foreach (var warning in warnings)
        {
            await environment.Console.Error.WriteLineAsync("warning: " + warning).ConfigureAwait(false);
        }

        if (findings.Count > 0)
        {
            throw PublisherException.Signature(
                "The audit failed. Treat unregistered documents as a stolen key (docs/runbook-incidentes.md):\n  "
                + string.Join("\n  ", findings));
        }

        await environment.Console.Out.WriteLineAsync($"Audit passed: {checkedDocuments} documents match the register.")
            .ConfigureAwait(false);
    }

    private static void CheckCurrent(
        string key,
        byte[] envelope,
        IReadOnlyList<ReleaseEntry> log,
        List<string> findings,
        List<string> warnings)
    {
        var hash = Hashes.Of(envelope).ToString();
        var entry = log.LastOrDefault(candidate => candidate.EnvelopeSha256 == hash);
        if (entry is null)
        {
            findings.Add($"{key} is not in the register (SHA-256 {hash}).");
        }
        else if (entry.Sequence < log.Max(candidate => candidate.Sequence))
        {
            warnings.Add($"{key} is an older registered document ({entry.Sequence}). Was the newest one deployed?");
        }
    }

    private static async Task<IReadOnlyList<long>> SequencesAsync(
        PublisherEnvironment environment,
        string site,
        ManifestChannel channel,
        IReadOnlyList<ReleaseEntry> log,
        CancellationToken cancellationToken)
    {
        var newest = log.Select(entry => entry.Sequence).DefaultIfEmpty(0).Max();
        var sequences = new SortedSet<long>(log.Select(entry => entry.Sequence).Order().TakeLast(SiteLayout.HistoryLength));
        for (var sequence = newest + 1; sequence <= newest + ProbedBeyondRegister; sequence++)
        {
            sequences.Add(sequence);
        }

        // A folder can be listed, so nothing in it goes unnoticed; a web site can only be probed.
        if (!SiteReader.IsWebAddress(site))
        {
            var store = new LocalFolderObjectStore(environment.Resolve(site));
            foreach (var key in await store.ListKeysAsync(SiteLayout.HistoryPrefix(channel), cancellationToken).ConfigureAwait(false))
            {
                if (SiteLayout.TryParseHistory(channel, key, out var sequence))
                {
                    sequences.Add(sequence);
                }
            }
        }

        return [.. sequences];
    }
}
