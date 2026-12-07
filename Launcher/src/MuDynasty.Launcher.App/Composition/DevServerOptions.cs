// <copyright file="DevServerOptions.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Composition;

using MuDynasty.Launcher.App.Updates;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Security;

/// <summary>
/// A server of a developer on this computer ("--dev-server &lt;url&gt; --dev-key &lt;keyId&gt;:&lt;base64&gt;"),
/// laid out like the publisher output, with one additional root key. Only a Debug build accepts it.
/// </summary>
/// <param name="Server">The loopback address of the server, ending in '/'.</param>
/// <param name="RootKey">The root key which signs its keys document.</param>
public sealed record DevServerOptions(Uri Server, TrustedKey RootKey)
{
    private const string ServerArgument = "--dev-server";
    private const string KeyArgument = "--dev-key";
    private const int PublicKeyBytes = 32;

    /// <summary>Gets the endpoints of the server. Nothing but loopback http and the host of the launcher releases is allowed.</summary>
    public LauncherEndpoints Endpoints => new(
        [new Uri(this.Server.AbsoluteUri + "manifests/{channel}.json")],
        new Uri(this.Server, "api/server/status"),
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { LauncherDefaults.FeedHost },
        AllowLoopbackHttp: true);

    /// <summary>Gets the addresses of the keys document.</summary>
    public IReadOnlyList<Uri> KeysUrls => [new Uri(this.Server, "manifests/keys.json")];

    /// <summary>Reads the command line.</summary>
    /// <param name="args">The arguments.</param>
    /// <param name="debugBuild">Whether this build may use a developer server.</param>
    /// <returns>The options, or <see langword="null"/> if neither argument is present.</returns>
    /// <exception cref="ArgumentException">
    /// When the arguments are used in a build which does not allow them, come alone or have a wrong value.
    /// </exception>
    public static DevServerOptions? Parse(IReadOnlyList<string> args, bool debugBuild)
    {
        ArgumentNullException.ThrowIfNull(args);

        // The feed of the self update is checked here too, so that a refused option ends the launcher the same way.
        _ = DeveloperFeed.Parse(args, debugBuild);
        var server = Value(args, ServerArgument);
        var key = Value(args, KeyArgument);
        if (server is null && key is null)
        {
            return null;
        }

        if (!debugBuild)
        {
            throw new ArgumentException($"{ServerArgument} and {KeyArgument} only work in a Debug build.");
        }

        if (server is null || key is null)
        {
            throw new ArgumentException($"{ServerArgument} and {KeyArgument} need each other.");
        }

        return new DevServerOptions(ParseServer(server), ParseKey(key));
    }

    private static string? Value(IReadOnlyList<string> args, string name)
    {
        for (var i = 0; i < args.Count; i++)
        {
            if (args[i] == name)
            {
                return i + 1 < args.Count ? args[i + 1] : throw new ArgumentException($"{name} needs a value.");
            }
        }

        return null;
    }

    private static Uri ParseServer(string text)
    {
        if (!Uri.TryCreate(text.EndsWith('/') ? text : text + "/", UriKind.Absolute, out var server)
            || server.Scheme != Uri.UriSchemeHttp
            || server.IdnHost is not ("127.0.0.1" or "localhost")
            || server.UserInfo.Length > 0
            || server.Query.Length > 0
            || server.Fragment.Length > 0)
        {
            throw new ArgumentException($"{ServerArgument} needs an address such as http://127.0.0.1:8080/.");
        }

        return server;
    }

    private static TrustedKey ParseKey(string text)
    {
        var separator = text.IndexOf(':', StringComparison.Ordinal);
        var bytes = new byte[PublicKeyBytes + 1];
        if (separator <= 0
            || !Convert.TryFromBase64String(text[(separator + 1)..], bytes, out var length)
            || length != PublicKeyBytes)
        {
            throw new ArgumentException($"{KeyArgument} needs <keyId>:<public key of {PublicKeyBytes} bytes in base64>.");
        }

        return new TrustedKey(text[..separator], bytes.AsMemory(0, PublicKeyBytes));
    }
}
