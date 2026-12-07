// <copyright file="VelopackUpdateEngineFactory.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

using System.IO;
using MuDynasty.Launcher.App.Composition;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Transfer;
using Velopack.Locators;
using Velopack.Sources;

/// <summary>
/// The source of a feed: the releases of a repository on GitHub (the public repository of the launcher), or the
/// files below an address. A developer may replace where the bytes come from, never what is accepted.
/// </summary>
internal sealed class VelopackUpdateEngineFactory : IUpdateEngineFactory
{
    private readonly string? _developerFolder;
    private readonly IVelopackLocator? _locator;
    private readonly long _maxPackageBytes;

    /// <summary>Initializes a new instance of the <see cref="VelopackUpdateEngineFactory"/> class.</summary>
    /// <param name="developerFolder">The folder of "--dev-feed", if given.</param>
    /// <param name="locator">The installation; <see langword="null"/> means the one of this process.</param>
    /// <param name="limits">The size limits; <see langword="null"/> means the usual ones.</param>
    public VelopackUpdateEngineFactory(string? developerFolder, IVelopackLocator? locator = null, LauncherLimits? limits = null)
    {
        this._maxPackageBytes = (limits ?? new LauncherLimits()).MaxFileBytes;
        this._developerFolder = developerFolder;
        this._locator = locator;
    }

    /// <inheritdoc />
    public IUpdateEngine Create(Uri feed, string version, IBandwidthLimiter? limiter)
        => new VelopackUpdateEngine(this.SourceOf(feed, limiter), version, this._locator);

    /// <summary>Chooses the source of a feed.</summary>
    /// <param name="feed">The feed of the manifest.</param>
    /// <param name="limiter">The speed limit of the download; <see langword="null"/> means none. Every download from
    /// an address is bounded in size. A developer folder is copied without either.</param>
    /// <returns>The source.</returns>
    internal IUpdateSource SourceOf(Uri feed, IBandwidthLimiter? limiter = null)
    {
        ArgumentNullException.ThrowIfNull(feed);
        if (this._developerFolder is { } folder)
        {
            return new SimpleFileSource(new DirectoryInfo(folder));
        }

        var downloader = new ThrottledFileDownloader(limiter, this._maxPackageBytes);

        // GithubSource wants the address of the repository; the manifest writes folders with a final '/'.
        return string.Equals(feed.IdnHost, LauncherDefaults.FeedHost, StringComparison.OrdinalIgnoreCase)
            ? new GithubSource(feed.AbsoluteUri.TrimEnd('/'), accessToken: null, prerelease: false, downloader)
            : new SimpleWebSource(feed, downloader);
    }
}
