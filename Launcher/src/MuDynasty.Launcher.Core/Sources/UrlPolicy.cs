// <copyright file="UrlPolicy.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Sources;

using MuDynasty.Launcher.Core.Configuration;

/// <summary>Which addresses the launcher may request.</summary>
internal static class UrlPolicy
{
    /// <summary>Checks an address: https on an allowed host, or loopback http when tests allow it.</summary>
    /// <param name="url">The address.</param>
    /// <param name="endpoints">The configured endpoints.</param>
    /// <returns>Whether it may be requested.</returns>
    public static bool IsAllowed(Uri url, LauncherEndpoints endpoints)
    {
        if (!url.IsAbsoluteUri || url.UserInfo.Length > 0)
        {
            return false;
        }

        if (url.Scheme == Uri.UriSchemeHttps)
        {
            return endpoints.AllowedHosts.Any(host => string.Equals(host, url.IdnHost, StringComparison.OrdinalIgnoreCase));
        }

        return url.Scheme == Uri.UriSchemeHttp
            && endpoints.AllowLoopbackHttp
            && url.IdnHost is "127.0.0.1" or "localhost";
    }
}
