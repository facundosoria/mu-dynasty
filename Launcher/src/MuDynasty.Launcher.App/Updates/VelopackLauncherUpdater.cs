// <copyright file="VelopackLauncherUpdater.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.SelfUpdate;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Transfer;

/// <summary>
/// The self update of the launcher (plan §4.5): the feed of the verified manifest is asked for the release which the
/// manifest names, the gate accepts only that one, and the downloaded package is checked again before it is applied.
/// </summary>
internal sealed partial class VelopackLauncherUpdater : ILauncherSelfUpdater
{
    private const string HookPrefix = "--veloapp";

    private readonly IManifestProvider _manifests;
    private readonly ILauncherUpdateGate _gate;
    private readonly IUpdateEngineFactory _engines;
    private readonly IFileHasher _hasher;
    private readonly PackagePublisherCheck _publisherCheck;
    private readonly LauncherCoreOptions _options;
    private readonly IBandwidthLimiter _limiter;
    private readonly IReadOnlyList<string> _restartArguments;
    private readonly ILogger<VelopackLauncherUpdater> _logger;

    /// <summary>Initializes a new instance of the <see cref="VelopackLauncherUpdater"/> class.</summary>
    /// <param name="manifests">The source of manifests.</param>
    /// <param name="gate">The rule which accepts an update.</param>
    /// <param name="engines">The updaters.</param>
    /// <param name="hasher">Hashes packages.</param>
    /// <param name="publisherCheck">Checks the signature of a package.</param>
    /// <param name="options">The running version and the pinned publishers.</param>
    /// <param name="limiter">The speed limit of the player, which the optional update obeys.</param>
    /// <param name="arguments">The command line, which the new launcher receives again.</param>
    /// <param name="logger">The logger.</param>
    public VelopackLauncherUpdater(
        IManifestProvider manifests,
        ILauncherUpdateGate gate,
        IUpdateEngineFactory engines,
        IFileHasher hasher,
        PackagePublisherCheck publisherCheck,
        LauncherCoreOptions options,
        IBandwidthLimiter limiter,
        IReadOnlyList<string> arguments,
        ILogger<VelopackLauncherUpdater> logger)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        this._manifests = manifests;
        this._gate = gate;
        this._engines = engines;
        this._hasher = hasher;
        this._publisherCheck = publisherCheck;
        this._options = options;
        this._limiter = limiter;
        this._restartArguments = arguments.Where(argument => !argument.StartsWith(HookPrefix, StringComparison.OrdinalIgnoreCase)).ToList();
        this._logger = logger;
    }

    /// <inheritdoc />
    public Task<LauncherUpdateStatus> UpdateAsync(CancellationToken cancellationToken)
        => this.GuardAsync(
            async () =>
            {
                var manifest = await this._manifests.GetLatestAsync(cancellationToken).ConfigureAwait(false);
                return await this.TryUpdateAsync(manifest, claimRestart: null, cancellationToken).ConfigureAwait(false);
            },
            cancellationToken);

    /// <inheritdoc />
    public Task<LauncherUpdateStatus> UpdateQuietlyAsync(
        VerifiedManifest manifest,
        Func<CancellationToken, Task<VerifiedManifest?>> claimRestart,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(claimRestart);

        // A manifest without a launcher block is normal here: the player asked for nothing.
        return manifest.Manifest.Launcher is null
            ? Task.FromResult(LauncherUpdateStatus.UpToDate)
            : this.GuardAsync(() => this.TryUpdateAsync(manifest, claimRestart, cancellationToken), cancellationToken);
    }

    private static LauncherUpdateCandidate Candidate(UpdateOffer offer)
    {
        // Velopack writes hashes in capital letters; the contract writes them small.
        return Sha256Hash.TryParse(offer.FullPackageSha256?.ToLowerInvariant(), out var hash)
            ? new LauncherUpdateCandidate(offer.Version, hash)
            : throw new LauncherPackageRejectedException($"The feed gives no SHA-256 for version {offer.Version}.");
    }

    [SuppressMessage("Design", "CA1031", Justification = "A failed update becomes a status; the launcher stays open.")]
    private async Task<LauncherUpdateStatus> GuardAsync(Func<Task<LauncherUpdateStatus>> update, CancellationToken cancellationToken)
    {
        try
        {
            return await update().ConfigureAwait(false);
        }
        catch (LauncherPackageRejectedException exception)
        {
            this.LogPackageRejected(exception.Message);
            return LauncherUpdateStatus.Rejected;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            this.LogFailed(exception);
            return LauncherUpdateStatus.Failed;
        }
    }

    private async Task<LauncherUpdateStatus> TryUpdateAsync(
        VerifiedManifest manifest,
        Func<CancellationToken, Task<VerifiedManifest?>>? claimRestart,
        CancellationToken cancellationToken)
    {
        if (manifest.Manifest.Launcher is not { } release)
        {
            this.LogRejected(LauncherUpdateDecision.RejectedNotInManifest, "none");
            return LauncherUpdateStatus.Rejected;
        }

        // A version which is not newer than the running one needs no feed: there are no downgrades.
        if (this._gate.Decide(this._options.LauncherVersion, null, manifest) == LauncherUpdateDecision.UpToDate)
        {
            this.LogUpToDate(release.Version);
            return LauncherUpdateStatus.UpToDate;
        }

        // Only the optional update is held to the speed limit; the player waits for the required one.
        var engine = this._engines.Create(release.Feed, release.Version, claimRestart is null ? null : this._limiter);
        if (!engine.IsInstalled)
        {
            this.LogNotInstalled(release.Version);
            return LauncherUpdateStatus.NotInstalled;
        }

        var offer = await engine.CheckAsync(cancellationToken).ConfigureAwait(false);
        var candidate = offer is null ? null : Candidate(offer);
        var decision = this._gate.Decide(this._options.LauncherVersion, candidate, manifest);
        if (decision != LauncherUpdateDecision.Apply)
        {
            this.LogRejected(decision, offer?.Version ?? "none");
            return LauncherUpdateStatus.Rejected;
        }

        this.LogDownloading(release.Version);
        Task VerifyPackageAsync(string package, CancellationToken token) => this.VerifyAsync(package, release, token);
        await engine.DownloadAsync(VerifyPackageAsync, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        if (claimRestart is not null)
        {
            // The wait may last as long as a game: the publication and the file may have changed.
            var latest = await claimRestart(cancellationToken).ConfigureAwait(false);
            if (latest is null || this._gate.Decide(this._options.LauncherVersion, candidate, latest) != LauncherUpdateDecision.Apply)
            {
                this.LogPostponed(release.Version);
                return LauncherUpdateStatus.Postponed;
            }

            await engine.RecheckAsync(VerifyPackageAsync, cancellationToken).ConfigureAwait(false);
        }

        this.LogApplying(release.Version);
        engine.ApplyAndRestart(this._restartArguments);
        return LauncherUpdateStatus.Restarting;
    }

    private async Task VerifyAsync(string package, LauncherReleaseInfo release, CancellationToken cancellationToken)
    {
        var hash = await this._hasher.HashFileAsync(package, cancellationToken).ConfigureAwait(false);
        if (!hash.Equals(release.PackageSha256))
        {
            throw new LauncherPackageRejectedException($"The downloaded package of version {release.Version} differs from the manifest.");
        }

        if (this._options.PinnedPublishers.Count > 0)
        {
            await this._publisherCheck.VerifyAsync(package, this._options.PinnedPublishers, cancellationToken).ConfigureAwait(false);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The launcher update was refused: {Decision}, offered version {Offered}.")]
    private partial void LogRejected(LauncherUpdateDecision decision, string offered);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The launcher package was refused: {Reason}")]
    private partial void LogPackageRejected(string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The launcher was not installed with its installer; version {Version} cannot replace it.")]
    private partial void LogNotInstalled(string version);

    [LoggerMessage(Level = LogLevel.Information, Message = "The launcher is current; the manifest names {Version}.")]
    private partial void LogUpToDate(string version);

    [LoggerMessage(Level = LogLevel.Information, Message = "Downloading launcher {Version}.")]
    private partial void LogDownloading(string version);

    [LoggerMessage(Level = LogLevel.Information, Message = "Launcher {Version} is downloaded but not applied now.")]
    private partial void LogPostponed(string version);

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying launcher {Version} and starting again.")]
    private partial void LogApplying(string version);

    [LoggerMessage(Level = LogLevel.Error, Message = "The launcher update failed.")]
    private partial void LogFailed(Exception exception);
}
