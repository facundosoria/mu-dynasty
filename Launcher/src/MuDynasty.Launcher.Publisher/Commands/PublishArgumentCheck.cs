// <copyright file="PublishArgumentCheck.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Commands;

using System.Text.RegularExpressions;
using MuDynasty.Launcher.Core.Manifest;

/// <summary>
/// Refuses a wrong command line before anything is read, asked or written. The shapes are those of the
/// manifest schema.
/// </summary>
internal static partial class PublishArgumentCheck
{
    private const int MaxExpirationDays = 180;
    private const int MaxHostLength = 253;
    private const int MaxPort = 65535;
    private const int MaxBaseUrls = 8;

    /// <summary>Checks the options of a publication.</summary>
    /// <param name="arguments">The options.</param>
    /// <param name="channel">The channel.</param>
    public static void Check(PublishArguments arguments, ManifestChannel channel)
    {
        RequireVersion("--version", arguments.Version);
        RequireVersion("--min-launcher-version", arguments.MinLauncherVersion);
        KeygenCommand.RequireKeyId(arguments.KeyId);
        KeygenCommand.RequireKeyId(arguments.ExecKeyId);
        if (arguments.ExpiresInDays is < 1 or > MaxExpirationDays)
        {
            throw PublisherException.Usage($"--expires-in-days goes from 1 to {MaxExpirationDays}.");
        }

        if (arguments.ServerHost.Length > MaxHostLength || !HostPattern().IsMatch(arguments.ServerHost))
        {
            throw PublisherException.Usage($"--server-host '{arguments.ServerHost}' is not a host name or address, without port.");
        }

        if (arguments.ServerPort is < 1 or > MaxPort)
        {
            throw PublisherException.Usage($"--server-port goes from 1 to {MaxPort}.");
        }

        if (arguments.ProtocolVersion is { } protocol && !ProtocolVersionPattern().IsMatch(protocol))
        {
            throw PublisherException.Usage($"--protocol-version '{protocol}' is not five digits.");
        }

        CheckBaseUrls(arguments.BaseUrls);
        LauncherRelease(arguments);
        if (arguments.AllowUnsignedExecutables && channel != ManifestChannel.Test)
        {
            throw PublisherException.Rejected("--allow-unsigned-executables is only accepted with --channel test.");
        }

        CheckFullPackage(arguments);
    }

    /// <summary>The launcher release which the command line names.</summary>
    /// <param name="arguments">The options.</param>
    /// <returns>The release, or null when none of its options is given.</returns>
    public static LauncherReleaseInfo? LauncherRelease(PublishArguments arguments)
    {
        SetupMarkers.Refuse(arguments.LauncherFeed, "--launcher-feed");
        var values = new[] { arguments.LauncherVersion, arguments.LauncherFeed, arguments.LauncherPackageSha256 };
        if (values.All(value => value is null))
        {
            return null;
        }

        if (arguments.LauncherVersion is null
            || !Sha256Hash.TryParse(arguments.LauncherPackageSha256, out var hash)
            || !TryParseFolderUrl(arguments.LauncherFeed, out var feed)
            || feed.Scheme != Uri.UriSchemeHttps)
        {
            throw PublisherException.Usage(
                "A launcher release needs --launcher-version, an https --launcher-feed ending in '/' (no query, fragment or "
                + "user) and a lowercase --launcher-package-sha256.");
        }

        RequireVersion("--launcher-version", arguments.LauncherVersion);
        return new LauncherReleaseInfo(arguments.LauncherVersion, feed, hash);
    }

    private static void RequireVersion(string option, string? version)
    {
        if (version is not null && !VersionPattern().IsMatch(version))
        {
            throw PublisherException.Usage($"{option} '{version}' is not a version such as 1.0.3.");
        }
    }

    // The address of a folder: files are named by appending to it.
    private static bool TryParseFolderUrl(string? text, out Uri url)
    {
        url = null!;
        if (text is null || !FolderUrlPattern().IsMatch(text) || !Uri.TryCreate(text, UriKind.Absolute, out var parsed))
        {
            return false;
        }

        url = parsed;
        return parsed.UserInfo.Length == 0;
    }

    private static void CheckBaseUrls(IReadOnlyList<string> texts)
    {
        if (texts.Count is 0 or > MaxBaseUrls || texts.Distinct(StringComparer.Ordinal).Count() != texts.Count)
        {
            throw PublisherException.Usage($"Give 1 to {MaxBaseUrls} different --base-url addresses.");
        }

        foreach (var text in texts)
        {
            // Plain http is only useful against a local test server.
            if (!TryParseFolderUrl(text, out var url)
                || !(url.Scheme == Uri.UriSchemeHttps || url.IsLoopback))
            {
                throw PublisherException.Usage(
                    $"--base-url '{text}' is not an https address ending in '/', without query, fragment or user.");
            }
        }
    }

    private static void CheckFullPackage(PublishArguments arguments)
    {
        if (arguments.FullPackage is not null && arguments.FullPackageFile is not null)
        {
            throw PublisherException.Usage("Use either --full-package or --full-package-file.");
        }

        if (arguments.FullPackageUrl is not { } packageUrl)
        {
            return;
        }

        if (!Uri.TryCreate(packageUrl, UriKind.Absolute, out var url)
            || !packageUrl.StartsWith("https://", StringComparison.Ordinal)
            || url.Scheme != Uri.UriSchemeHttps)
        {
            throw PublisherException.Usage("--full-package-url must be an https address.");
        }

        if (arguments.FullPackage is null && arguments.FullPackageFile is null)
        {
            throw PublisherException.Usage("--full-package-url needs --full-package or --full-package-file, for the size and hash.");
        }
    }

    // "\z" instead of "$": the latter also matches before a trailing line feed.
    [GeneratedRegex(@"^(0|[1-9][0-9]{0,8})\.(0|[1-9][0-9]{0,8})\.(0|[1-9][0-9]{0,8})(?:-[0-9A-Za-z.-]{1,32})?\z")]
    private static partial Regex VersionPattern();

    [GeneratedRegex(@"^(?:[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)*\z")]
    private static partial Regex HostPattern();

    [GeneratedRegex(@"^[0-9]{5}\z")]
    private static partial Regex ProtocolVersionPattern();

    [GeneratedRegex(@"^https?://[^/?#@\s]+/(?:[^?#\s]*/)?\z")]
    private static partial Regex FolderUrlPattern();
}
