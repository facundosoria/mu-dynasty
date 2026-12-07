// <copyright file="LauncherEndpoints.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Configuration;

/// <summary>Where the launcher connects to.</summary>
/// <param name="ManifestUrls">Tried in order; "{channel}" is replaced (L9: CDN first, then web).</param>
/// <param name="ServerStatusUrl">The web GET /api/server/status, optional.</param>
/// <param name="AllowedHosts">Exact host names; every request is checked against it.</param>
/// <param name="AllowLoopbackHttp">Tests only; must be false in Release builds (asserted at startup).</param>
public sealed record LauncherEndpoints(
    IReadOnlyList<Uri> ManifestUrls,
    Uri? ServerStatusUrl,
    IReadOnlySet<string> AllowedHosts,
    bool AllowLoopbackHttp);
