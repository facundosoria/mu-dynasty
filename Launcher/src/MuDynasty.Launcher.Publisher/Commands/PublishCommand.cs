// <copyright file="PublishCommand.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Commands;

using System.CommandLine;
using MuDynasty.Launcher.Publisher.Releases;
using MuDynasty.Launcher.Publisher.Rules;
using MuDynasty.Launcher.Publisher.Storage;

/// <summary><c>mud-publish publish</c>: the command line of <see cref="PublishRunner"/>.</summary>
internal static class PublishCommand
{
    /// <summary>The default validity of a manifest.</summary>
    public const int DefaultExpirationDays = 90;

    /// <summary>Creates the command.</summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The command.</returns>
    public static Command Create(PublisherEnvironment environment)
    {
        var source = CommandLine.Required("--source", "The version folder (Client\\versions\\<BuildId>). It is only read.");
        var store = CommandLine.Required("--store", "The site folder (dist).");
        var channel = CommandLine.Required("--channel", "stable or test.");
        var version = CommandLine.Required("--version", "The client version, for example 1.0.3.");
        var key = CommandLine.Required("--key", "The key file of the channel (pub-<channel>).");
        var keyId = CommandLine.Required("--key-id", "The id of the channel key.");
        var execKey = CommandLine.Required("--exec-key", "The key file of the executables (exec).");
        var execKeyId = CommandLine.Required("--exec-key-id", "The id of the executables key.");
        var serverHost = CommandLine.Required("--server-host", "The game server.");
        var serverPort = new Option<int>("--server-port") { Description = "The game server port.", Required = true };
        var baseUrl = new Option<string[]>("--base-url") { Description = "Where the packs are served, ending in '/'. Repeatable.", Required = true };
        var rules = CommandLine.Optional("--rules", $"The rules. Default: {PublishRules.DefaultPath}.");
        var roots = CommandLine.Optional("--roots", $"The public root keys. Default: {RootKeys.DefaultPath}.");
        var releases = CommandLine.Optional("--releases", $"The release register folder. Default: {ReleaseLog.DefaultFolder}.");
        var repository = CommandLine.Optional("--repository", "The repository with the client-v<version> tags. Default: the current folder.");
        var expires = new Option<int>("--expires-in-days")
        {
            Description = "Days until the manifest expires (1 to 180).",
            DefaultValueFactory = _ => DefaultExpirationDays,
        };
        var minLauncher = CommandLine.Optional("--min-launcher-version", "The oldest accepted launcher. Default: as published.");
        var protocol = CommandLine.Optional("--protocol-version", "The protocol version of the client. Default: as published.");
        var launcherVersion = CommandLine.Optional("--launcher-version", "The current launcher version. Default: as published.");
        var launcherFeed = CommandLine.Optional("--launcher-feed", "The launcher update feed, ending in '/'.");
        var launcherHash = CommandLine.Optional("--launcher-package-sha256", "The SHA-256 of the launcher package.");
        var fullPackage = CommandLine.Optional("--full-package", "Builds the ZIP with the complete client here.");
        var fullPackageFile = CommandLine.Optional("--full-package-file", "An uploaded ZIP of this version, to name it in the manifest.");
        var fullPackageUrl = CommandLine.Optional("--full-package-url", "Where players download the ZIP (MEGA).");
        var allowTest = CommandLine.Switch("--allow-test-build", "Publishes a development build. Test channel only.");
        var allowUnsigned = CommandLine.Switch("--allow-unsigned-executables", "Skips a pinned Authenticode publisher. Test channel only.");
        var discard = CommandLine.Switch("--discard-previous", "Ignores a published manifest which is no longer accepted.");
        var dryRun = CommandLine.Switch("--dry-run", "Does everything except writing.");
        var command = new Command("publish", "Packs, signs and writes a client version to the site folder.")
        {
            source, store, channel, version, key, keyId, execKey, execKeyId, serverHost, serverPort, baseUrl, rules, roots,
            releases, repository, expires, minLauncher, protocol, launcherVersion, launcherFeed, launcherHash, fullPackage,
            fullPackageFile, fullPackageUrl, allowTest, allowUnsigned, discard, dryRun,
        };
        return command.WithAction(environment, (result, cancellationToken) => new PublishRunner(environment).RunAsync(
            new PublishArguments
            {
                Source = result.GetRequiredValue(source),
                Store = result.GetRequiredValue(store),
                Channel = result.GetRequiredValue(channel),
                Version = result.GetRequiredValue(version),
                Key = result.GetRequiredValue(key),
                KeyId = result.GetRequiredValue(keyId),
                ExecKey = result.GetRequiredValue(execKey),
                ExecKeyId = result.GetRequiredValue(execKeyId),
                ServerHost = result.GetRequiredValue(serverHost),
                ServerPort = result.GetRequiredValue(serverPort),
                BaseUrls = result.GetRequiredValue(baseUrl),
                Rules = result.GetValue(rules),
                Roots = result.GetValue(roots),
                Releases = result.GetValue(releases),
                Repository = result.GetValue(repository),
                ExpiresInDays = result.GetValue(expires),
                MinLauncherVersion = result.GetValue(minLauncher),
                ProtocolVersion = result.GetValue(protocol),
                LauncherVersion = result.GetValue(launcherVersion),
                LauncherFeed = result.GetValue(launcherFeed),
                LauncherPackageSha256 = result.GetValue(launcherHash),
                FullPackage = result.GetValue(fullPackage),
                FullPackageFile = result.GetValue(fullPackageFile),
                FullPackageUrl = result.GetValue(fullPackageUrl),
                AllowTestBuild = result.GetValue(allowTest),
                AllowUnsignedExecutables = result.GetValue(allowUnsigned),
                DiscardPrevious = result.GetValue(discard),
                DryRun = result.GetValue(dryRun),
            },
            cancellationToken));
    }
}
