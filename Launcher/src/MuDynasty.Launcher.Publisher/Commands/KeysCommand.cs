// <copyright file="KeysCommand.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Commands;

using System.CommandLine;
using System.Text.Json;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Publisher.Building;
using MuDynasty.Launcher.Publisher.Releases;
using MuDynasty.Launcher.Publisher.Signing;
using MuDynasty.Launcher.Publisher.Storage;

/// <summary><c>mud-publish keys</c>: signs the keys document with a root key and writes it to the store.</summary>
internal static class KeysCommand
{
    private const string DefaultInput = "Launcher/publish/keys-input.json";

    private static readonly JsonSerializerOptions PayloadOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <summary>Creates the command.</summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The command.</returns>
    public static Command Create(PublisherEnvironment environment)
    {
        var input = CommandLine.Optional("--input", $"The keys input file. Default: {DefaultInput}.");
        var rootKey = CommandLine.Required("--root-key", "The encrypted private key file of a root.");
        var rootKeyId = CommandLine.Required("--root-key-id", "The id of that root.");
        var store = CommandLine.Required("--store", "The site folder (dist).");
        var roots = CommandLine.Optional("--roots", $"The public root keys. Default: {RootKeys.DefaultPath}.");
        var releases = CommandLine.Optional("--releases", $"The release register folder. Default: {ReleaseLog.DefaultFolder}.");
        var dryRun = CommandLine.Switch("--dry-run", "Signs and checks without writing anything.");
        var command = new Command("keys", "Signs the publishing keys document with a root key.")
        {
            input, rootKey, rootKeyId, store, roots, releases, dryRun,
        };
        return command.WithAction(environment, (result, cancellationToken) => RunAsync(
            environment,
            new Arguments(
                result.GetValue(input) ?? DefaultInput,
                result.GetRequiredValue(rootKey),
                result.GetRequiredValue(rootKeyId),
                result.GetRequiredValue(store),
                result.GetValue(roots),
                result.GetValue(releases) ?? ReleaseLog.DefaultFolder,
                result.GetValue(dryRun)),
            cancellationToken));
    }

    private static async Task RunAsync(PublisherEnvironment environment, Arguments arguments, CancellationToken cancellationToken)
    {
        KeygenCommand.RequireKeyId(arguments.RootKeyId);
        var now = environment.Time.GetUtcNow();
        var roots = RootKeys.Load(environment, arguments.Roots);
        var store = environment.OpenStore(environment.Resolve(arguments.Store));
        var site = new PublishedSite(store, roots);
        var input = KeysInput.Load(environment.Resolve(arguments.Input));
        var log = ReleaseLog.ForKeys(environment.Resolve(arguments.Releases));
        var logged = log.Read();
        var previous = await site.TryReadKeysAsync(now, allowExpired: true, cancellationToken).ConfigureAwait(false);
        CheckAgainstPrevious(input, previous?.Document, logged);

        var payload = JsonSerializer.SerializeToUtf8Bytes(
            new
            {
                schema = 1,
                product = "mu-dynasty-client",
                version = input.Version,
                publishedAt = ManifestAssembler.Format(now),
                expiresAt = input.ExpiresAt,
                keys = input.Keys,
                revoked = input.Revoked,
                minimumManifestSequence = input.MinimumManifestSequence,
            },
            PayloadOptions);
        var problems = SchemaValidator.Validate(SchemaValidator.Keys, payload);
        if (problems.Count > 0)
        {
            throw PublisherException.Signature("The keys document breaks its schema:\n  " + string.Join("\n  ", problems));
        }

        var root = KeyUnlocker.Unlock(environment, arguments.RootKey, arguments.RootKeyId);
        if (!roots.TryGet(root.KeyId, out var trusted) || !trusted.PublicKey.Span.SequenceEqual(root.PublicKey.Span))
        {
            throw PublisherException.Signature($"'{root.KeyId}' is not a trusted root key, or the file holds another key.");
        }

        var envelope = EnvelopeWriter.SignKeys(payload, root);
        var verified = site.VerifyKeys(envelope, now, input.Version);
        if (arguments.DryRun)
        {
            await environment.Console.Out.WriteLineAsync($"Dry run: keys version {input.Version} is valid. Nothing was written.")
                .ConfigureAwait(false);
            return;
        }

        // Registered first: a registered document which never went out is harmless, the opposite is an alarm.
        log.Append(new ReleaseEntry(
            ReleaseEntry.KeysKind,
            input.Version,
            null,
            Hashes.Of(envelope).ToString(),
            verified.PayloadSha256.ToString(),
            [root.KeyId],
            ManifestAssembler.Format(now),
            UnsignedExecutables: false,
            Previous: string.Empty));
        await SiteLayout.WriteStaticFilesAsync(store, cancellationToken).ConfigureAwait(false);
        await SiteLayout.PutDocumentAsync(store, SiteLayout.Keys, envelope, cancellationToken).ConfigureAwait(false);
        await environment.Console.Out.WriteLineAsync(
            $"Keys version {input.Version}, signed by {root.KeyId}, written to the store. Deploy it and commit the register.")
            .ConfigureAwait(false);
    }

    private static void CheckAgainstPrevious(KeysInput input, KeysDocument? previous, IReadOnlyList<ReleaseEntry> logged)
    {
        var newest = Math.Max(previous?.Version ?? 0, logged.Select(entry => entry.Sequence).DefaultIfEmpty(0).Max());
        if (input.Version <= newest)
        {
            throw PublisherException.Rejected($"Keys version {input.Version} is not greater than the published version {newest}.");
        }

        if (previous is null)
        {
            return;
        }

        // A later document never forgets a revocation nor lowers a minimum: both undo the answer to an incident.
        var forgotten = previous.Revoked.Except(input.Revoked).ToList();
        if (forgotten.Count > 0)
        {
            throw PublisherException.Rejected($"These keys were revoked and must stay revoked: {string.Join(", ", forgotten)}.");
        }

        foreach (var (channel, minimum) in previous.MinimumManifestSequence)
        {
            if (input.MinimumManifestSequence.GetValueOrDefault(Channels.Name(channel)) < minimum)
            {
                throw PublisherException.Rejected($"The minimum sequence of {Channels.Name(channel)} cannot go below {minimum}.");
            }
        }
    }

    private sealed record Arguments(
        string Input,
        string RootKey,
        string RootKeyId,
        string Store,
        string? Roots,
        string Releases,
        bool DryRun);
}
