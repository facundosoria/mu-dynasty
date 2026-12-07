// <copyright file="PublishRunner.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Commands;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Publisher.Building;
using MuDynasty.Launcher.Publisher.Gate;
using MuDynasty.Launcher.Publisher.Objects;
using MuDynasty.Launcher.Publisher.Packaging;
using MuDynasty.Launcher.Publisher.Releases;
using MuDynasty.Launcher.Publisher.Reporting;
using MuDynasty.Launcher.Publisher.Rules;
using MuDynasty.Launcher.Publisher.Signing;
using MuDynasty.Launcher.Publisher.Storage;

/// <summary>
/// Publishes a client version: gate, control socket, filter, user folder, kinds, published manifest,
/// compression, packs, manifest, upload (the manifest last), full package and report.
/// </summary>
internal sealed class PublishRunner
{
    private const string FirstLauncherVersion = "0.1.0";

    // Above this share of the size limit of launchers, the publisher warns.
    private const double EnvelopeWarningShare = 0.75;

    private readonly PublisherEnvironment _environment;
    private readonly List<string> _warnings = [];

    /// <summary>Initializes a new instance of the <see cref="PublishRunner"/> class.</summary>
    /// <param name="environment">The environment.</param>
    public PublishRunner(PublisherEnvironment environment)
    {
        this._environment = environment;
    }

    /// <summary>Publishes a version.</summary>
    /// <param name="arguments">The options.</param>
    /// <param name="cancellationToken">Cancels the publication. Running it again is safe.</param>
    /// <returns>A task.</returns>
    public async Task RunAsync(PublishArguments arguments, CancellationToken cancellationToken)
    {
        var channel = Channels.Parse(arguments.Channel);
        PublishArgumentCheck.Check(arguments, channel);
        var rules = PublishRules.Load(this._environment.Resolve(arguments.Rules ?? PublishRules.DefaultPath));
        var source = this._environment.Resolve(arguments.Source);

        // Steps 1 to 5: nothing is signed or written before the version passed all of them.
        var gateProblems = await BuildGate.CheckAsync(
            this._environment,
            source,
            this._environment.Resolve(arguments.Repository ?? "."),
            arguments.Version,
            channel,
            arguments.AllowTestBuild,
            cancellationToken).ConfigureAwait(false);
        foreach (var problem in gateProblems)
        {
            this.Warn("Test build allowed: " + problem);
        }

        var files = await ClientPreparer.PrepareAsync(source, rules, cancellationToken).ConfigureAwait(false);
        var criticalBytes = files.Where(file => file.Kind == FileKind.Critical).Sum(file => file.Size);
        if (criticalBytes > ClientPreparer.CriticalBudgetBytes)
        {
            this.Warn($"The critical files have {criticalBytes} bytes, more than {ClientPreparer.CriticalBudgetBytes}.");
        }

        var unsigned = this.CheckAuthenticode(files, rules, arguments.AllowUnsignedExecutables);

        // Step 6: what is published now, and the keys.
        var now = TruncateToSeconds(this._environment.Time.GetUtcNow());
        var store = this._environment.OpenStore(this._environment.Resolve(arguments.Store));
        var site = new PublishedSite(store, RootKeys.Load(this._environment, arguments.Roots));
        var keys = await site.TryReadKeysAsync(now, allowExpired: false, cancellationToken).ConfigureAwait(false)
            ?? throw PublisherException.Signature("The store has no keys document. Publish it first with 'mud-publish keys'.");
        var releases = this._environment.Resolve(arguments.Releases ?? ReleaseLog.DefaultFolder);
        var log = ReleaseLog.ForChannel(releases, channel);
        var published = await PublishedChannel
            .ReadAsync(site, store, keys, channel, log.Read(), now, arguments.DiscardPrevious, cancellationToken)
            .ConfigureAwait(false);
        await RequireOtherChannelAsync(store, channel, cancellationToken).ConfigureAwait(false);
        var previous = published.Manifest;
        var launcher = PublishArgumentCheck.LauncherRelease(arguments) ?? previous?.Launcher;
        var sequence = Math.Max(published.HighestSequence + 1, keys.Document.MinimumManifestSequence.GetValueOrDefault(channel));
        sequence = Math.Max(sequence, 1);

        var channelKey = KeyUnlocker.Unlock(this._environment, arguments.Key, arguments.KeyId);
        var executablesKey = KeyUnlocker.Unlock(this._environment, arguments.ExecKey, arguments.ExecKeyId);
        foreach (var warning in PublishingKeyCheck.Check(keys.Document, channelKey, executablesKey, channel, launcher is not null, now))
        {
            this.Warn(warning);
        }

        var changes = ExecutableChange.Compare(files, previous);
        ExecutableChange.Print(this._environment.Console.Out, changes);
        if (!arguments.DryRun)
        {
            this.Confirm(arguments.Version, channel, sequence);
        }

        // A publication which fails before it is registered removes the packs it added; afterwards they stay,
        // so that running it again finishes the work.
        var packer = new ObjectPacker(store, arguments.DryRun);
        var registered = false;
        try
        {
            // Steps 7 and 8: compress and write the packs.
            var packed = await packer.PackAsync(files, previous, cancellationToken).ConfigureAwait(false);

            // The full package is built before the manifest, which may name its size and hash.
            var package = await this.BuildFullPackageAsync(arguments, rules, files, now, cancellationToken).ConfigureAwait(false);

            // Step 9: assemble, validate, sign and read back as a launcher does.
            var settings = new ManifestSettings
            {
                Channel = channel,
                Version = arguments.Version,
                Sequence = sequence,
                PublishedAt = now,
                ExpiresAt = now.AddDays(arguments.ExpiresInDays),
                MinLauncherVersion = arguments.MinLauncherVersion ?? previous?.MinLauncherVersion ?? FirstLauncherVersion,
                Server = new ServerEndpoint(arguments.ServerHost, arguments.ServerPort),
                Entry = files.First(file => file.Path.Value.Equals(rules.Entry, StringComparison.OrdinalIgnoreCase)).Path.Value,
                UserFolderName = rules.UserFolderName,
                ProtocolVersion = arguments.ProtocolVersion ?? previous?.Client.ProtocolVersion,
                BaseUrls = arguments.BaseUrls,
                Integrity = rules.Integrity,
                FullPackage = arguments.FullPackageUrl is { } url && package is { } built
                    ? new FullPackageInfo(new Uri(url), built.Size, built.Sha256)
                    : null,
                Launcher = launcher,
            };
            var envelope = this.SignManifest(site, keys, settings, packed, channelKey, executablesKey, now, out var verified);

            var report = this.BuildReport(settings, files, previous, packed, envelope.Length, package);
            if (arguments.DryRun)
            {
                report.Print(this._environment.Console.Out);
                await this._environment.Console.Out.WriteLineAsync("Dry run: nothing was written.").ConfigureAwait(false);
                return;
            }

            // Step 10: register, then the history, then the current manifest. Every pack is already in place.
            log.Append(new ReleaseEntry(
                ReleaseEntry.ManifestKind,
                sequence,
                arguments.Version,
                Hashes.Of(envelope).ToString(),
                verified.PayloadSha256.ToString(),
                [channelKey.KeyId, executablesKey.KeyId],
                ManifestAssembler.Format(now),
                unsigned,
                Previous: string.Empty));
            registered = true;
            await SiteLayout.WriteStaticFilesAsync(store, cancellationToken).ConfigureAwait(false);
            await SiteLayout.PutDocumentAsync(store, SiteLayout.History(channel, sequence), envelope, cancellationToken).ConfigureAwait(false);
            await SiteLayout.PutDocumentAsync(store, SiteLayout.Manifest(channel), envelope, cancellationToken).ConfigureAwait(false);
            await SitePruner.PruneAsync(store, cancellationToken).ConfigureAwait(false);

            // Step 12.
            var reportFolder = arguments.FullPackage is null
                ? this._environment.WorkingDirectory
                : Path.GetDirectoryName(this._environment.Resolve(arguments.FullPackage))!;
            await File.WriteAllBytesAsync(Path.Combine(reportFolder, PublishReport.FileName), report.ToJson(), cancellationToken)
                .ConfigureAwait(false);
            report.Print(this._environment.Console.Out);
            await this._environment.Console.Out
                .WriteLineAsync("Published to the site folder. Run 'mud-publish deploy' and commit the release register.")
                .ConfigureAwait(false);
        }
        finally
        {
            if (!registered)
            {
                await this.RemoveAddedPacksAsync(packer).ConfigureAwait(false);
            }
        }
    }

    private static DateTimeOffset TruncateToSeconds(DateTimeOffset time)
        => DateTimeOffset.FromUnixTimeSeconds(time.ToUnixTimeSeconds());

    private static async Task RequireOtherChannelAsync(IObjectStore store, ManifestChannel channel, CancellationToken cancellationToken)
    {
        foreach (var other in Channels.All.Where(other => other != channel))
        {
            var missing = await SitePruner.MissingPacksAsync(store, other, cancellationToken).ConfigureAwait(false);
            if (missing.Count > 0)
            {
                throw PublisherException.Store(
                    $"The site folder lacks {missing.Count} packs of the {Channels.Name(other)} channel; deploying it would break "
                    + "that channel. Restore the folder, or remove that manifest from it.");
            }
        }
    }

    private bool CheckAuthenticode(IReadOnlyList<PreparedFile> files, PublishRules rules, bool allowUnsigned)
    {
        var publishers = rules.Authenticode.Publishers;
        if (publishers.Count == 0)
        {
            return false;
        }

        var failures = new List<string>();
        foreach (var file in files.Where(file => file.Kind == FileKind.Executable))
        {
            using var handle = File.OpenHandle(file.Source.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            var result = this._environment.Authenticode.Verify(handle, file.Source.FullPath, publishers);
            if (result != AuthenticodeResult.Valid)
            {
                failures.Add($"{file.Path}: {result}");
            }
        }

        if (failures.Count == 0)
        {
            return false;
        }

        var list = string.Join("\n  ", failures);
        if (!allowUnsigned)
        {
            throw PublisherException.Rejected("Executables without a valid Authenticode signature of the publisher:\n  " + list);
        }

        this.Warn("Unsigned executables allowed:\n  " + list);
        return true;
    }

    private byte[] SignManifest(
        PublishedSite site,
        VerifiedKeys keys,
        ManifestSettings settings,
        PackResult packed,
        SigningKey channelKey,
        SigningKey executablesKey,
        DateTimeOffset now,
        out VerifiedManifest verified)
    {
        var payload = ManifestAssembler.Build(settings, packed);
        var problems = SchemaValidator.Validate(SchemaValidator.Manifest, payload);
        if (problems.Count > 0)
        {
            throw PublisherException.Signature("The manifest breaks its schema:\n  " + string.Join("\n  ", problems));
        }

        var envelope = EnvelopeWriter.SignManifest(payload, channelKey, executablesKey);
        var limit = this._environment.MaxEnvelopeBytes;
        if (envelope.Length > limit)
        {
            throw PublisherException.Rejected($"The envelope has {envelope.Length} bytes; launchers accept at most {limit}.");
        }

        if (envelope.Length > limit * EnvelopeWarningShare)
        {
            this.Warn($"The envelope has {envelope.Length} bytes, {100 * envelope.Length / limit} % of the {limit} which launchers accept.");
        }

        verified = site.VerifyManifest(envelope, keys, settings.Channel, now);
        return envelope;
    }

    private void Confirm(string version, ManifestChannel channel, long sequence)
    {
        var answer = this._environment.Console.ReadLine(
            $"Publishing to {Channels.Name(channel)} with sequence {sequence}. Type the version ({version}) to confirm");
        if (answer?.Trim() != version)
        {
            throw PublisherException.Rejected("Not confirmed. Nothing was written.");
        }
    }

    private async Task<(long Size, Sha256Hash Sha256)?> BuildFullPackageAsync(
        PublishArguments arguments,
        PublishRules rules,
        IReadOnlyList<PreparedFile> files,
        DateTimeOffset publishedAt,
        CancellationToken cancellationToken)
    {
        if (arguments.FullPackageFile is { } existing)
        {
            return await FullPackageBuilder
                .VerifyAsync(this._environment.Resolve(existing), rules.UserFolderName, files, cancellationToken)
                .ConfigureAwait(false);
        }

        if (arguments.FullPackage is not { } output)
        {
            return null;
        }

        if (arguments.DryRun)
        {
            this.Warn("Dry run: the full package is not built.");
            return null;
        }

        return await FullPackageBuilder
            .BuildAsync(this._environment.Resolve(output), rules.UserFolderName, arguments.Version, files, publishedAt, cancellationToken)
            .ConfigureAwait(false);
    }

    private PublishReport BuildReport(
        ManifestSettings settings,
        IReadOnlyList<PreparedFile> files,
        ClientManifest? previous,
        PackResult packed,
        int envelopeBytes,
        (long Size, Sha256Hash Sha256)? package)
    {
        var changed = files
            .Where(file => previous is null
                || !previous.FilesByPath.TryGetValue(file.Path, out var before)
                || before.Sha256 != file.Sha256)
            .Select(file => file.Path.Value)
            .ToList();
        return new PublishReport
        {
            Channel = Channels.Name(settings.Channel),
            Version = settings.Version,
            Sequence = settings.Sequence,
            NewFiles = changed,
            FileCount = files.Count,
            ObjectCount = packed.Files.Select(file => file.Object).Distinct().Count(),
            TotalBytes = files.Sum(file => file.Size),
            PackCount = packed.Packs.Count,
            PackBytes = packed.Packs.Sum(pack => pack.Size),
            UploadedPacks = packed.NewPacks.Count,
            UploadedBytes = packed.UploadedBytes,
            ReusedFiles = packed.ReusedFiles,
            Compacted = packed.Compacted,
            Kinds = PublishReport.TotalsByKind(packed),
            EnvelopeBytes = envelopeBytes,
            FullPackageSize = package?.Size,
            FullPackageSha256 = package?.Sha256.ToString(),
            Warnings = this._warnings,
        };
    }

    private async Task RemoveAddedPacksAsync(ObjectPacker packer)
    {
        try
        {
            // Not cancellable: it also runs after a cancellation.
            await packer.RemoveAddedAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The failure which brought the publication here is the one to report.
            this.Warn($"Some new packs stay in the site folder until the next publication: {exception.Message}");
        }
    }

    private void Warn(string message)
    {
        this._warnings.Add(message);
        this._environment.Console.Error.WriteLine("warning: " + message);
    }
}
