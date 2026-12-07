// <copyright file="DeployCommand.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Commands;

using System.CommandLine;
using System.Text.RegularExpressions;
using MuDynasty.Launcher.Publisher.Storage;

/// <summary><c>mud-publish deploy</c>: checks the site folder and uploads it with <c>wrangler pages deploy</c>.</summary>
internal static partial class DeployCommand
{
    private const string ProductionBranch = "main";
    private const int MaxListedFiles = 20;

    // What wrangler leaves in the folder it runs in. It never uploads these folders.
    private static readonly string[] WranglerFolders = [".wrangler/cache/", ".wrangler/tmp/", "node_modules/.cache/"];

    /// <summary>Creates the command.</summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The command.</returns>
    public static Command Create(PublisherEnvironment environment)
    {
        var store = CommandLine.Required("--store", "The site folder (dist).");
        var project = CommandLine.Required("--project", "The Cloudflare Pages project.");
        var wrangler = new Option<string>("--wrangler")
        {
            Description = "The wrangler program, signed in with 'wrangler login'.",
            DefaultValueFactory = _ => OperatingSystem.IsWindows() ? "wrangler.cmd" : "wrangler",
        };
        var command = new Command("deploy", "Uploads the site folder to Cloudflare Pages.") { store, project, wrangler };
        return command.WithAction(environment, (result, cancellationToken) => RunAsync(
            environment,
            environment.Resolve(result.GetRequiredValue(store)),
            result.GetRequiredValue(project),
            result.GetRequiredValue(wrangler),
            cancellationToken));
    }

    /// <summary>
    /// Refuses a folder which holds anything but the site, which Pages would not take or which would break a
    /// channel. Pages runs <c>_worker.js</c> and <c>functions/</c> and applies <c>_redirects</c>, so only the
    /// known layout is deployed, with the cache rules the publisher writes.
    /// </summary>
    /// <param name="folder">The site folder.</param>
    /// <param name="warnings">Where warnings are printed.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task.</returns>
    public static async Task CheckSiteAsync(string folder, TextWriter warnings, CancellationToken cancellationToken)
    {
        var store = new LocalFolderObjectStore(folder);
        var files = Directory.Exists(folder) ? new DirectoryInfo(folder).GetFiles("*", SearchOption.AllDirectories) : [];
        var site = new List<FileInfo>(files.Length);
        var unexpected = new List<string>();
        foreach (var file in files)
        {
            var key = Path.GetRelativePath(folder, file.FullName).Replace(Path.DirectorySeparatorChar, '/');
            if (SiteLayout.IsSiteFile(key))
            {
                site.Add(file);
            }
            else if (WranglerFolders.Any(prefix => key.StartsWith(prefix, StringComparison.Ordinal)))
            {
                await warnings.WriteLineAsync($"warning: ignored, wrangler does not upload it: {key}").ConfigureAwait(false);
            }
            else
            {
                unexpected.Add(key);
            }
        }

        if (unexpected.Count > 0)
        {
            unexpected.Sort(StringComparer.Ordinal);
            throw PublisherException.Store(
                $"The site folder holds {unexpected.Count} files which are not part of the site. Remove them:\n  "
                + string.Join("\n  ", unexpected.Take(MaxListedFiles)));
        }

        var keys = await store.ListKeysAsync(string.Empty, cancellationToken).ConfigureAwait(false);
        foreach (var required in new[] { SiteLayout.Keys, SiteLayout.Headers, SiteLayout.NotFoundPage })
        {
            if (!keys.Contains(required))
            {
                throw PublisherException.Store($"The site folder lacks {required}: {folder}");
            }
        }

        foreach (var (key, content) in new[]
        {
            (SiteLayout.Headers, SiteLayout.HeadersContent), (SiteLayout.NotFoundPage, SiteLayout.NotFoundContent),
        })
        {
            var found = await store.TryGetAsync(key, cancellationToken).ConfigureAwait(false);
            if (!content.Span.SequenceEqual(found))
            {
                throw PublisherException.Store($"{key} is not what the publisher writes. Publish again to restore it.");
            }
        }

        if (site.Count > SiteLayout.MaxSiteFiles)
        {
            throw PublisherException.Store($"The site has {site.Count} files; Pages takes {SiteLayout.MaxSiteFiles}.");
        }

        var large = site.FirstOrDefault(file => file.Length > SiteLayout.MaxSiteFileBytes);
        if (large is not null)
        {
            throw PublisherException.Store($"The site holds a file which is too large: {large.FullName}");
        }

        foreach (var channel in Channels.All)
        {
            var missing = await SitePruner.MissingPacksAsync(store, channel, cancellationToken).ConfigureAwait(false);
            if (missing.Count > 0)
            {
                throw PublisherException.Store($"{missing.Count} packs of the {Channels.Name(channel)} channel are missing.");
            }
        }

        foreach (var key in keys.Where(key => key.StartsWith(SiteLayout.PackPrefix, StringComparison.Ordinal)))
        {
            var (hash, _) = await Hashes.OfFileAsync(Path.Combine(folder, key), cancellationToken).ConfigureAwait(false);
            if (key != SiteLayout.Pack(hash))
            {
                throw PublisherException.Store($"The pack {key} is damaged.");
            }
        }
    }

    private static async Task RunAsync(
        PublisherEnvironment environment,
        string folder,
        string project,
        string wrangler,
        CancellationToken cancellationToken)
    {
        // The name reaches a batch file, so nothing but a plain project name is passed on.
        if (!ProjectPattern().IsMatch(project))
        {
            throw PublisherException.Usage($"'{project}' is not a Pages project name.");
        }

        await CheckSiteAsync(folder, environment.Console.Error, cancellationToken).ConfigureAwait(false);

        // The folder is passed as ".", so that no path text reaches the batch file of wrangler.
        var result = await environment.Processes
            .RunAsync(wrangler, ["pages", "deploy", ".", "--project-name", project, "--branch", ProductionBranch], folder, cancellationToken)
            .ConfigureAwait(false);
        await environment.Console.Out.WriteLineAsync(result.Output).ConfigureAwait(false);
        if (result.ExitCode != 0)
        {
            throw PublisherException.Store($"wrangler ended with code {result.ExitCode}. Running the command again is safe.");
        }
    }

    [GeneratedRegex(@"^[a-z0-9][a-z0-9-]{0,57}\z")]
    private static partial Regex ProjectPattern();
}
