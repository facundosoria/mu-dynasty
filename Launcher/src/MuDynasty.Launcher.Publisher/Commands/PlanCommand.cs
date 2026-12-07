// <copyright file="PlanCommand.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Commands;

using System.CommandLine;
using MuDynasty.Launcher.Publisher.Building;
using MuDynasty.Launcher.Publisher.Releases;
using MuDynasty.Launcher.Publisher.Rules;
using MuDynasty.Launcher.Publisher.Storage;

/// <summary><c>mud-publish plan</c>: shows the programs which a publication would change, without signing.</summary>
internal static class PlanCommand
{
    /// <summary>Creates the command.</summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The command.</returns>
    public static Command Create(PublisherEnvironment environment)
    {
        var source = CommandLine.Required("--source", "The version folder.");
        var store = CommandLine.Required("--store", "The site folder (dist).");
        var channel = CommandLine.Required("--channel", "stable or test.");
        var rules = CommandLine.Optional("--rules", $"The rules. Default: {PublishRules.DefaultPath}.");
        var roots = CommandLine.Optional("--roots", $"The public root keys. Default: {RootKeys.DefaultPath}.");
        var releases = CommandLine.Optional("--releases", $"The release register folder. Default: {ReleaseLog.DefaultFolder}.");
        var command = new Command("plan", "Shows the executables which a publication would change.")
        {
            source, store, channel, rules, roots, releases,
        };
        return command.WithAction(environment, async (result, cancellationToken) =>
        {
            var target = Channels.Parse(result.GetRequiredValue(channel));
            var loaded = PublishRules.Load(environment.Resolve(result.GetValue(rules) ?? PublishRules.DefaultPath));
            var files = await ClientPreparer
                .PrepareAsync(environment.Resolve(result.GetRequiredValue(source)), loaded, cancellationToken)
                .ConfigureAwait(false);
            var folder = environment.OpenStore(environment.Resolve(result.GetRequiredValue(store)));
            var site = new PublishedSite(folder, RootKeys.Load(environment, result.GetValue(roots)));
            var now = environment.Time.GetUtcNow();
            var keys = await site.TryReadKeysAsync(now, allowExpired: true, cancellationToken).ConfigureAwait(false);
            var log = ReleaseLog.ForChannel(environment.Resolve(result.GetValue(releases) ?? ReleaseLog.DefaultFolder), target);
            var published = keys is null
                ? null
                : (await PublishedChannel
                    .ReadAsync(site, folder, keys, target, log.Read(), now, discard: false, cancellationToken)
                    .ConfigureAwait(false)).Manifest;
            ExecutableChange.Print(environment.Console.Out, ExecutableChange.Compare(files, published));
        });
    }
}
