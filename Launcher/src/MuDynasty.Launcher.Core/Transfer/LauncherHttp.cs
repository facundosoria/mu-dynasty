// <copyright file="LauncherHttp.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

using System.Net;
using MuDynasty.Launcher.Core.Configuration;

/// <summary>The HTTP handler which the manifest provider and the downloader expect.</summary>
internal static class LauncherHttp
{
    /// <summary>Creates a handler which leaves redirections to the launcher, which checks their hosts.</summary>
    /// <param name="options">The transfer options.</param>
    /// <returns>The handler.</returns>
    public static SocketsHttpHandler CreateHandler(TransferOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.None,
            UseCookies = false,
            EnableMultipleHttp2Connections = true,
            MaxConnectionsPerServer = Math.Max(1, options.Parallelism),
        };
    }
}
