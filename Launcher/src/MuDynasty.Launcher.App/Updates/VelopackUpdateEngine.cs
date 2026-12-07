// <copyright file="VelopackUpdateEngine.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

using System.IO;
using Velopack;
using Velopack.Locators;
using Velopack.Logging;
using Velopack.Sources;

/// <summary>
/// <see cref="UpdateManager"/> of Velopack, limited to what ADR-L010 allows: full packages only, so that the bytes
/// are the published ones, no downgrades, only the version of the manifest, and every package checked before Velopack
/// uses it. A feed which is ahead of the manifest, or which also keeps older releases, therefore blocks nobody.
/// </summary>
internal sealed class VelopackUpdateEngine : IUpdateEngine
{
    /// <summary>The release channel of the packages.</summary>
    public const string Channel = "win";

    private const string PackageExtension = ".nupkg";

    private readonly IVelopackLocator? _locator;
    private readonly VerifiedSource _source;
    private readonly UpdateManager _manager;
    private UpdateInfo? _offer;

    /// <summary>Initializes a new instance of the <see cref="VelopackUpdateEngine"/> class.</summary>
    /// <param name="source">Where the releases come from.</param>
    /// <param name="version">The version of the manifest; the other releases of the feed are ignored.</param>
    /// <param name="locator">The installation; <see langword="null"/> means the one of this process.</param>
    public VelopackUpdateEngine(IUpdateSource source, string version, IVelopackLocator? locator = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        this._source = new VerifiedSource(source, SemanticVersion.Parse(version));
        this._locator = locator;
        var options = new UpdateOptions
        {
            AllowVersionDowngrade = false,
            ExplicitChannel = Channel,
            MaximumDeltasBeforeFallback = -1,
        };
        this._manager = new UpdateManager(this._source, options, locator);
    }

    /// <inheritdoc />
    public bool IsInstalled => this._manager.IsInstalled;

    private string PackagesFolder => (this._locator ?? VelopackLocator.Current).PackagesDir
        ?? throw new InvalidOperationException("This installation has no folder for packages.");

    /// <inheritdoc />
    public async Task<UpdateOffer?> CheckAsync(CancellationToken cancellationToken)
    {
        this._offer = null;
        var found = await this._manager.CheckForUpdatesAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
        if (found is null)
        {
            return null;
        }

        this._offer = found;
        var release = found.TargetFullRelease;
        return new UpdateOffer(release.Version.ToString(), release.SHA256);
    }

    /// <inheritdoc />
    public async Task DownloadAsync(Func<string, CancellationToken, Task> verify, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(verify);
        var offer = this._offer ?? throw new InvalidOperationException("Nothing was offered.");
        var release = offer.TargetFullRelease;
        var target = this.PackagePath(release);

        // A file of an earlier attempt would be used without being downloaded, and so without being checked first.
        File.Delete(target);
        this._source.Verify = verify;
        try
        {
            var full = new UpdateInfo(release, isDowngrade: false);
            await this._manager.DownloadUpdatesAsync(full, cancelToken: cancellationToken).ConfigureAwait(false);
            await verify(target, cancellationToken).ConfigureAwait(false);
        }
        catch (LauncherPackageRejectedException)
        {
            File.Delete(target);
            throw;
        }
        finally
        {
            this._source.Verify = null;
        }
    }

    /// <inheritdoc />
    public Task RecheckAsync(Func<string, CancellationToken, Task> verify, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(verify);
        var offer = this._offer ?? throw new InvalidOperationException("Nothing was offered.");
        return verify(this.PackagePath(offer.TargetFullRelease), cancellationToken);
    }

    /// <inheritdoc />
    public void ApplyAndRestart(IReadOnlyList<string> restartArguments)
    {
        ArgumentNullException.ThrowIfNull(restartArguments);
        var offer = this._offer ?? throw new InvalidOperationException("Nothing was offered.");
        this._manager.ApplyUpdatesAndRestart(offer.TargetFullRelease, [.. restartArguments]);
    }

    // The feed chooses the file name, so it may not leave the folder of the packages.
    private string PackagePath(VelopackAsset release)
    {
        var name = release.FileName;
        if (string.IsNullOrEmpty(name)
            || name != Path.GetFileName(name)
            || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || !name.EndsWith(PackageExtension, StringComparison.OrdinalIgnoreCase))
        {
            throw new LauncherPackageRejectedException("The feed names a package file which is not a plain package name.");
        }

        return Path.Combine(this.PackagesFolder, name);
    }

    // Shows Velopack only the wanted version; it would otherwise take the newest one of the feed. Runs the check between
    // the download and everything which Velopack does with the file afterwards, such as taking the new Update.exe out
    // of it.
    private sealed class VerifiedSource(IUpdateSource inner, SemanticVersion wanted) : IUpdateSource
    {
        public Func<string, CancellationToken, Task>? Verify { get; set; }

        public async Task<VelopackAssetFeed> GetReleaseFeed(
            IVelopackLogger logger, string? appId, string channel, Guid? stagingId = null, VelopackAsset? latestLocalRelease = null)
        {
            var feed = await inner.GetReleaseFeed(logger, appId, channel, stagingId, latestLocalRelease).ConfigureAwait(false);
            return new VelopackAssetFeed { Assets = feed.Assets.Where(asset => asset.Version == wanted).ToArray() };
        }

        public async Task DownloadReleaseEntry(
            IVelopackLogger logger, VelopackAsset releaseEntry, string localFile, Action<int> progress, CancellationToken cancelToken = default)
        {
            var verify = this.Verify ?? throw new InvalidOperationException("Packages are only downloaded with a check.");
            await inner.DownloadReleaseEntry(logger, releaseEntry, localFile, progress, cancelToken).ConfigureAwait(false);
            await verify(localFile, cancelToken).ConfigureAwait(false);
        }
    }
}
