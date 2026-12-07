// <copyright file="VerifyCommand.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Commands;

using System.CommandLine;
using MuDynasty.Launcher.Publisher.Storage;

/// <summary><c>mud-publish verify</c>: reads a manifest with the readers of the launcher.</summary>
internal static class VerifyCommand
{
    /// <summary>Creates the command.</summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The command.</returns>
    public static Command Create(PublisherEnvironment environment)
    {
        var envelope = CommandLine.Required("--envelope", "The manifest envelope: a file or an address.");
        var keys = CommandLine.Optional("--keys", "The keys envelope. Default: keys.json next to the manifest.");
        var roots = CommandLine.Optional("--roots", $"The public root keys. Default: {RootKeys.DefaultPath}.");
        var channel = new Option<string>("--channel") { Description = "stable or test.", DefaultValueFactory = _ => "stable" };
        var command = new Command("verify", "Checks a manifest as the launcher does.") { envelope, keys, roots, channel };
        return command.WithAction(environment, async (result, cancellationToken) =>
        {
            var target = Channels.Parse(result.GetRequiredValue(channel));
            var location = result.GetRequiredValue(envelope);
            var keysLocation = result.GetValue(keys) ?? Sibling(environment, location);
            var manifestBytes = await SiteReader.TryReadAsync(environment, location, cancellationToken).ConfigureAwait(false)
                ?? throw PublisherException.Store($"The manifest does not exist: {location}");
            var keysBytes = await SiteReader.TryReadAsync(environment, keysLocation, cancellationToken).ConfigureAwait(false)
                ?? throw PublisherException.Store($"The keys document does not exist: {keysLocation}");

            var site = new PublishedSite(
                new LocalFolderObjectStore(environment.WorkingDirectory),
                RootKeys.Load(environment, result.GetValue(roots)));
            var now = environment.Time.GetUtcNow();
            var verifiedKeys = site.VerifyKeys(keysBytes, now, 0);
            var manifest = site.VerifyManifest(manifestBytes, verifiedKeys, target, now).Manifest;
            await environment.Console.Out.WriteLineAsync(
                $"Valid: {Channels.Name(manifest.Channel)} {manifest.Version}, sequence {manifest.Sequence}, "
                + $"{manifest.Files.Count} files, expires {manifest.ExpiresAt:yyyy-MM-dd}. Keys version {verifiedKeys.Document.Version}.")
                .ConfigureAwait(false);
        });
    }

    private static string Sibling(PublisherEnvironment environment, string location)
        => SiteReader.IsWebAddress(location)
            ? new Uri(new Uri(location), "keys.json").AbsoluteUri
            : Path.Combine(Path.GetDirectoryName(environment.Resolve(location))!, "keys.json");
}
