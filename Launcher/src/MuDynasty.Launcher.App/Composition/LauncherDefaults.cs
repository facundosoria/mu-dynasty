// <copyright file="LauncherDefaults.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Composition;

using System.Text.RegularExpressions;
using MuDynasty.Launcher.App.ViewModels;
using MuDynasty.Launcher.Core.Configuration;

/// <summary>
/// The addresses which are built into the launcher: the static site on Cloudflare Pages and the GitHub releases of
/// the launcher. <see cref="ReleasesOwner"/> has to be filled in before a Release build can start.
/// </summary>
internal static partial class LauncherDefaults
{
    /// <summary>The folder of the installation below the local application data of the player.</summary>
    public const string InstallFolderName = "MU Dynasty";

    /// <summary>
    /// The Cloudflare Pages project of the static site: <c>mu-dynasty</c>, or the closest name which was free. It has
    /// to match the <c>--base-url</c> and the <c>--project</c> of <c>mud-publish</c>.
    /// </summary>
    public const string PagesProject = "mu-dynasty"; // MU_SETUP: Cloudflare Pages project

    /// <summary>The host of the static site.</summary>
    public const string SiteHost = PagesProject + ".pages.dev";

    /// <summary>
    /// The host of the launcher releases (GitHub Releases of a public repository). The manifest may only name a feed
    /// on a listed host; where GitHub redirects the downloads to is the business of Velopack.
    /// </summary>
    public const string FeedHost = "github.com";

    /// <summary>The public repository which holds only the releases of the launcher.</summary>
    public const string ReleasesRepository = "mu-dynasty-launcher-releases"; // MU_SETUP: releases repository

    /// <summary>The value of <see cref="ReleasesOwner"/> until it is filled in. No GitHub account can have this name.</summary>
    public const string ReleasesOwnerPlaceholder = "__MU_SETUP_GITHUB_OWNER__";

    /// <summary>
    /// The GitHub account which owns <see cref="ReleasesRepository"/>. TO BE FILLED IN by the owner of the project
    /// (<c>docs/puesta-en-marcha.md</c>, <c>packaging/Set-ProductionValues.ps1</c>). <c>Pack-Launcher.ps1</c> reads
    /// this line, and neither it nor a Release build goes on while it holds the placeholder. The launcher takes the
    /// feed from the signed manifest, which has to name <c>https://github.com/&lt;owner&gt;/&lt;repository&gt;/</c>.
    /// </summary>
    public const string ReleasesOwner = "__MU_SETUP_GITHUB_OWNER__"; // MU_SETUP: GitHub account

    // Mirrors of the manifest and the keys on web servers, tried after the site (L9). None until the web exists:
    // add its host here. The first one also answers /api/server/status; without one the game server is asked by TCP.
    private static readonly string[] WebMirrorHosts = [];

    // The only hosts which the links of the window may open. Add the one of Discord together with its link.
    private static readonly string[] LinkHosts = [SiteHost];

    /// <summary>Gets the endpoints of the engine.</summary>
    public static LauncherEndpoints Endpoints { get; } = EndpointsFor(WebMirrorHosts);

    /// <summary>Gets the addresses of the keys document.</summary>
    public static IReadOnlyList<Uri> KeysUrls { get; } = KeysUrlsFor(WebMirrorHosts);

    /// <summary>
    /// Gets the links of the window. There is no Discord invitation yet, so the window hides that link.
    /// </summary>
    public static LauncherLinks Links { get; } = new(Allowed(new Uri($"https://{SiteHost}/")), Discord: null);

    /// <summary>The endpoints with a list of web mirrors.</summary>
    /// <param name="webMirrors">The hosts of the mirrors, in the order in which they are tried.</param>
    /// <returns>The endpoints.</returns>
    public static LauncherEndpoints EndpointsFor(IReadOnlyList<string> webMirrors)
    {
        ArgumentNullException.ThrowIfNull(webMirrors);
        return new LauncherEndpoints(
            [
                new Uri($"https://{SiteHost}/manifests/{{channel}}.json"),
                .. webMirrors.Select(host => new Uri($"https://{host}/api/client/manifest?channel={{channel}}")),
            ],
            webMirrors.Count == 0 ? null : new Uri($"https://{webMirrors[0]}/api/server/status"),
            new HashSet<string>([SiteHost, FeedHost, .. webMirrors], StringComparer.OrdinalIgnoreCase),
            AllowLoopbackHttp: false);
    }

    /// <summary>The addresses of the keys document with a list of web mirrors.</summary>
    /// <param name="webMirrors">The hosts of the mirrors, in the order in which they are tried.</param>
    /// <returns>The addresses.</returns>
    public static IReadOnlyList<Uri> KeysUrlsFor(IReadOnlyList<string> webMirrors)
    {
        ArgumentNullException.ThrowIfNull(webMirrors);
        return
        [
            new Uri($"https://{SiteHost}/manifests/keys.json"),
            .. webMirrors.Select(host => new Uri($"https://{host}/api/client/keys")),
        ];
    }

    /// <summary>Whether a text can be the name of a GitHub account, which the placeholder cannot.</summary>
    /// <param name="owner">The text.</param>
    /// <returns>Whether it is 1 to 39 letters, digits and single inner '-'.</returns>
    public static bool IsReleasesOwner(string owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        return GitHubAccount().IsMatch(owner);
    }

    /// <summary>Gets a link of the window only if it may be opened.</summary>
    /// <param name="link">The address.</param>
    /// <returns>The address, or <see langword="null"/> if it is not a secure address of a listed host.</returns>
    public static Uri? Allowed(Uri link)
        => link.IsAbsoluteUri
            && link.Scheme == Uri.UriSchemeHttps
            && link.UserInfo.Length == 0
            && LinkHosts.Contains(link.IdnHost, StringComparer.OrdinalIgnoreCase)
                ? link
                : null;

    // "\z" instead of "$": the latter also matches before a trailing line feed.
    [GeneratedRegex(@"^(?=.{1,39}\z)[A-Za-z0-9]+(?:-[A-Za-z0-9]+)*\z")]
    private static partial Regex GitHubAccount();
}
