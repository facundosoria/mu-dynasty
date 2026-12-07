// <copyright file="ManifestRules.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

using System.Text.RegularExpressions;
using MuDynasty.Launcher.Core.Configuration;

/// <summary>Checks the field values and the rules R1 to R12 which the JSON shape cannot express.</summary>
internal sealed partial class ManifestRules
{
    private const long MaxSequence = 9007199254740991;
    private const long MaxTotalBytes = 8L * 1024 * 1024 * 1024;
    private const long MaxPackBytes = 24L * 1024 * 1024;
    private const int MaxPacks = 900;
    private const int MaxBaseUrls = 8;
    private const int MaxGlobs = 256;
    private const int MaxGlobLength = 240;
    private const int MaxProcessRules = 512;
    private const int MinWindowTitleLength = 3;
    private const int MaxWindowTitleLength = 128;
    private const int MaxHostLength = 253;
    private const int MaxPort = 65535;
    private const int MaxFullCheckIntervalDays = 90;
    private static readonly TimeSpan MaxValidity = TimeSpan.FromDays(180);

    private readonly LauncherLimits _limits;

    /// <summary>Initializes a new instance of the <see cref="ManifestRules"/> class.</summary>
    /// <param name="limits">The size limits.</param>
    public ManifestRules(LauncherLimits limits)
    {
        this._limits = limits;
    }

    /// <summary>Checks the rules R7 and R8.</summary>
    /// <param name="document">The payload.</param>
    /// <param name="options">The expectations.</param>
    /// <returns>The publication and expiration dates.</returns>
    public static (DateTimeOffset PublishedAt, DateTimeOffset ExpiresAt) CheckDates(ManifestDocument.Root document, ManifestReadOptions options)
    {
        if (!UtcTimestamp.TryParse(document.PublishedAt, out var publishedAt)
            || !UtcTimestamp.TryParse(document.ExpiresAt, out var expiresAt))
        {
            throw Malformed("The dates must be written as yyyy-MM-ddTHH:mm:ssZ.");
        }

        if (publishedAt >= expiresAt || expiresAt - publishedAt > MaxValidity)
        {
            throw Malformed("A manifest is valid for more than zero and at most 180 days.");
        }

        if (publishedAt - options.Now > options.ClockSkewTolerance)
        {
            throw Reject(ManifestRejectionReason.NotYetValid, $"Published at {document.PublishedAt}.");
        }

        if (options.Now - expiresAt > options.ClockSkewTolerance)
        {
            throw Reject(ManifestRejectionReason.Expired, $"Expired at {document.ExpiresAt}.");
        }

        return (publishedAt, expiresAt);
    }

    /// <summary>Checks the rule R9.</summary>
    /// <param name="sequence">The sequence of the manifest.</param>
    /// <param name="minimum">The lowest accepted sequence.</param>
    public static void CheckSequence(long sequence, long minimum)
    {
        if (sequence is < 1 or > MaxSequence)
        {
            throw Malformed("The sequence is out of range.");
        }

        if (sequence < minimum)
        {
            throw Reject(ManifestRejectionReason.SequenceRollback, $"Sequence {sequence} is lower than {minimum}.");
        }
    }

    /// <summary>Checks the remaining values and creates the model.</summary>
    /// <param name="document">The payload.</param>
    /// <param name="channel">The channel, already checked.</param>
    /// <param name="publishedAt">The publication date, already checked.</param>
    /// <param name="expiresAt">The expiration date, already checked.</param>
    /// <returns>The manifest.</returns>
    public ClientManifest Build(ManifestDocument.Root document, ManifestChannel channel, DateTimeOffset publishedAt, DateTimeOffset expiresAt)
    {
        Require(SemanticVersionPattern().IsMatch(document.Version), "version");
        Require(SemanticVersionPattern().IsMatch(document.MinLauncherVersion), "minLauncherVersion");
        var server = BuildServer(document.Server);
        var baseUrls = BuildBaseUrls(document.BaseUrls);
        var packs = BuildPacks(document.Packs);
        var files = this.BuildFiles(document.Files);
        CheckPaths(files);
        CheckPackRanges(files, packs);
        var client = BuildClient(document.Client, files);
        var integrity = BuildIntegrity(document.Integrity);

        return new ClientManifest(
            1,
            ProductNames.Client,
            channel,
            document.Version,
            document.Sequence,
            publishedAt,
            expiresAt,
            document.MinLauncherVersion,
            server,
            client,
            baseUrls,
            packs,
            files,
            integrity,
            BuildFullPackage(document.FullPackage),
            BuildLauncher(document.Launcher));
    }

    private static ManifestRejectedException Reject(ManifestRejectionReason reason, string detail) => new(reason, detail);

    private static ManifestRejectedException Malformed(string detail) => Reject(ManifestRejectionReason.MalformedPayload, detail);

    private static void Require(bool condition, string field)
    {
        if (!condition)
        {
            throw Malformed($"Invalid value of '{field}'.");
        }
    }

    private static Sha256Hash ParseHash(string text, string field)
        => Sha256Hash.TryParse(text, out var hash) ? hash : throw Malformed($"'{field}' is not a lowercase SHA-256.");

    private static ServerEndpoint BuildServer(ManifestDocument.Server server)
    {
        Require(server.Host.Length <= MaxHostLength && HostPattern().IsMatch(server.Host), "server.host");
        Require(server.Port is >= 1 and <= MaxPort, "server.port");
        return new ServerEndpoint(server.Host, server.Port);
    }

    /// <summary>Rule R10 for URLs which must use HTTP or HTTPS; the allowed hosts are checked by the provider (R13).</summary>
    private static Uri ParseWebUrl(string text, string field)
    {
        if (!Uri.TryCreate(text, UriKind.Absolute, out var url) || (url.Scheme != Uri.UriSchemeHttps && url.Scheme != Uri.UriSchemeHttp))
        {
            throw Reject(ManifestRejectionReason.InvalidUrl, $"'{field}' must be an http or https URL.");
        }

        return url;
    }

    private static List<Uri> BuildBaseUrls(List<string> texts)
    {
        Require(texts.Count is >= 1 and <= MaxBaseUrls && texts.All(text => text is not null), "baseUrls");
        Require(texts.Distinct(StringComparer.Ordinal).Count() == texts.Count, "baseUrls");
        var urls = new List<Uri>(texts.Count);
        foreach (var text in texts)
        {
            var url = ParseWebUrl(text, "baseUrls");

            // A pack URL is the base URL followed by the pack hash.
            if (!text.EndsWith('/') || url.Query.Length > 0 || url.Fragment.Length > 0 || url.UserInfo.Length > 0)
            {
                throw Reject(ManifestRejectionReason.InvalidUrl, "A base URL ends with '/' and has no query, fragment or user.");
            }

            urls.Add(url);
        }

        return urls;
    }

    private static List<ManifestPack> BuildPacks(List<ManifestDocument.Pack> documents)
    {
        Require(documents.Count > 0, "packs");
        if (documents.Count > MaxPacks)
        {
            throw Reject(ManifestRejectionReason.LimitsExceeded, $"There are {documents.Count} packs.");
        }

        var packs = new List<ManifestPack>(documents.Count);
        var hashes = new HashSet<Sha256Hash>();
        foreach (var document in documents)
        {
            Require(document is not null, "packs");
            var hash = ParseHash(document!.Sha256, "packs.sha256");
            Require(document.Size >= 1, "packs.size");
            if (document.Size > MaxPackBytes)
            {
                throw Reject(ManifestRejectionReason.LimitsExceeded, $"The pack {hash} has {document.Size} bytes.");
            }

            if (!hashes.Add(hash))
            {
                throw Reject(ManifestRejectionReason.InconsistentFile, $"The pack {hash} is listed twice.");
            }

            packs.Add(new ManifestPack(hash, document.Size));
        }

        return packs;
    }

    /// <summary>Rule R2: no two files share a path, and no file is also a folder.</summary>
    private static void CheckPaths(List<ManifestFile> files)
    {
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in files)
        {
            if (!paths.Add(file.Path.Value))
            {
                throw Reject(ManifestRejectionReason.DuplicatePath, $"'{file.Path}' is listed twice.");
            }
        }

        foreach (var file in files)
        {
            var path = file.Path.Value;
            for (var separator = path.IndexOf('/', StringComparison.Ordinal); separator >= 0; separator = path.IndexOf('/', separator + 1))
            {
                if (paths.Contains(path[..separator]))
                {
                    throw Reject(ManifestRejectionReason.DuplicatePath, $"'{path[..separator]}' is both a file and a folder.");
                }
            }
        }
    }

    /// <summary>Rules R3a to R3d.</summary>
    private static void CheckPackRanges(List<ManifestFile> files, List<ManifestPack> packs)
    {
        var sizes = packs.ToDictionary(pack => pack.Sha256, pack => pack.Size);
        foreach (var file in files)
        {
            var stored = file.Object;
            if (!sizes.TryGetValue(stored.Pack, out var packSize))
            {
                throw Reject(ManifestRejectionReason.InconsistentFile, $"'{file.Path}' names a pack which is not listed.");
            }

            // Written as a subtraction so that a huge offset cannot overflow.
            if (stored.PackedSize > packSize || stored.Offset > packSize - stored.PackedSize)
            {
                throw Reject(ManifestRejectionReason.InconsistentFile, $"The range of '{file.Path}' ends after its pack.");
            }
        }

        var byPack = files.GroupBy(file => file.Object.Pack).ToList();
        foreach (var group in byPack)
        {
            ManifestFile? previous = null;
            foreach (var file in group.Where(f => f.Object.PackedSize > 0).OrderBy(f => f.Object.Offset))
            {
                if (previous is not null
                    && !IsSameStoredData(previous, file)
                    && file.Object.Offset < previous.Object.Offset + previous.Object.PackedSize)
                {
                    throw Reject(ManifestRejectionReason.OverlappingPackRange, $"'{previous.Path}' and '{file.Path}' overlap.");
                }

                previous = file;
            }
        }

        if (byPack.Count != packs.Count)
        {
            throw Reject(ManifestRejectionReason.InconsistentFile, "A pack has no file.");
        }
    }

    /// <summary>Files with identical contents may point to exactly the same range of a pack.</summary>
    private static bool IsSameStoredData(ManifestFile first, ManifestFile second)
        => first.Object == second.Object && first.Size == second.Size && first.Sha256 == second.Sha256;

    private static ClientInfo BuildClient(ManifestDocument.Client client, List<ManifestFile> files)
    {
        Require(client.ProtocolVersion is null || ProtocolVersionPattern().IsMatch(client.ProtocolVersion), "client.protocolVersion");
        if (!ManifestPath.TryCreate(client.Entry, out var entry, out var rejection))
        {
            throw Reject(ManifestRejectionReason.InvalidPath, $"client.entry: {rejection}.");
        }

        // The folder name becomes part of a path below the user profile.
        if (!UserFolderPattern().IsMatch(client.UserFolderName) || !ManifestPath.TryCreate(client.UserFolderName, out _, out _))
        {
            throw Reject(ManifestRejectionReason.InvalidEntry, "client.userFolderName is not a safe folder name.");
        }

        var entryFile = files.FirstOrDefault(file => file.Path.Equals(entry));
        if (entryFile is not { Kind: FileKind.Executable } || !entry.Value.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            throw Reject(ManifestRejectionReason.InvalidEntry, $"'{entry}' is not an executable of the manifest.");
        }

        return new ClientInfo(entry, client.UserFolderName, client.ProtocolVersion);
    }

    private static List<PathGlob> BuildGlobs(List<string> patterns, string field)
    {
        Require(patterns.Count <= MaxGlobs && patterns.All(pattern => pattern is not null), field);
        Require(patterns.Distinct(StringComparer.Ordinal).Count() == patterns.Count, field);
        var globs = new List<PathGlob>(patterns.Count);
        foreach (var pattern in patterns)
        {
            Require(pattern.Length <= MaxGlobLength && !pattern.Any(c => c is ':' or '"' or '<' or '>' or '|' || char.IsControl(c)), field);
            try
            {
                globs.Add(PathGlob.Parse(pattern));
            }
            catch (FormatException exception)
            {
                throw Malformed(exception.Message);
            }
        }

        return globs;
    }

    private static IntegrityPolicy BuildIntegrity(ManifestDocument.Integrity integrity)
    {
        Require(integrity.ProcessBlocklist.Count <= MaxProcessRules, "integrity.processBlocklist");
        Require(integrity.FullCheckIntervalDays is >= 1 and <= MaxFullCheckIntervalDays, "integrity.fullCheckIntervalDays");
        var rules = new List<ProcessRule>(integrity.ProcessBlocklist.Count);
        foreach (var rule in integrity.ProcessBlocklist)
        {
            Require(rule is not null && (rule.Image is null) != (rule.WindowTitle is null), "integrity.processBlocklist");
            Require(rule!.Image is null || ImagePattern().IsMatch(rule.Image), "integrity.processBlocklist.image");
            Require(
                rule.WindowTitle is null || rule.WindowTitle.Length is >= MinWindowTitleLength and <= MaxWindowTitleLength,
                "integrity.processBlocklist.windowTitle");
            rules.Add(new ProcessRule(rule.Image, rule.WindowTitle));
        }

        return new IntegrityPolicy(
            BuildGlobs(integrity.AllowedExtraFiles, "integrity.allowedExtraFiles"),
            BuildGlobs(integrity.BlockedExtraPatterns, "integrity.blockedExtraPatterns"),
            BuildGlobs(integrity.QuarantineExtraPatterns, "integrity.quarantineExtraPatterns"),
            rules,
            integrity.FullCheckIntervalDays);
    }

    private static FullPackageInfo? BuildFullPackage(ManifestDocument.FullPackage? package)
    {
        if (package is null)
        {
            return null;
        }

        var url = ParseWebUrl(package.Url, "fullPackage.url");
        if (url.Scheme != Uri.UriSchemeHttps)
        {
            throw Reject(ManifestRejectionReason.InvalidUrl, "fullPackage.url must use https.");
        }

        Require(package.Size >= 1, "fullPackage.size");
        return new FullPackageInfo(url, package.Size, ParseHash(package.Sha256, "fullPackage.sha256"));
    }

    private static LauncherReleaseInfo? BuildLauncher(ManifestDocument.Launcher? launcher)
    {
        if (launcher is null)
        {
            return null;
        }

        Require(SemanticVersionPattern().IsMatch(launcher.Version), "launcher.version");
        var feed = ParseWebUrl(launcher.Feed, "launcher.feed");

        // The names of the release files are appended to the feed URL.
        if (!launcher.Feed.EndsWith('/') || feed.Query.Length > 0 || feed.Fragment.Length > 0)
        {
            throw Reject(ManifestRejectionReason.InvalidUrl, "launcher.feed ends with '/' and has no query or fragment.");
        }

        return new LauncherReleaseInfo(launcher.Version, feed, ParseHash(launcher.PackageSha256, "launcher.packageSha256"));
    }

    // "\z" instead of "$": the latter also matches before a trailing line feed.
    [GeneratedRegex(@"^(0|[1-9][0-9]{0,8})\.(0|[1-9][0-9]{0,8})\.(0|[1-9][0-9]{0,8})(?:-[0-9A-Za-z.-]{1,32})?\z")]
    private static partial Regex SemanticVersionPattern();

    [GeneratedRegex(@"^(?:[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)*\z")]
    private static partial Regex HostPattern();

    [GeneratedRegex(@"^[A-Za-z0-9 _-][A-Za-z0-9 ._-]{0,63}\z")]
    private static partial Regex UserFolderPattern();

    [GeneratedRegex(@"^[0-9]{5}\z")]
    private static partial Regex ProtocolVersionPattern();

    [GeneratedRegex(@"^[^\\/:*?""<>|]{1,128}\z")]
    private static partial Regex ImagePattern();

    private List<ManifestFile> BuildFiles(List<ManifestDocument.File> documents)
    {
        Require(documents.Count > 0, "files");
        if (documents.Count > this._limits.MaxFiles)
        {
            throw Reject(ManifestRejectionReason.LimitsExceeded, $"There are {documents.Count} files.");
        }

        var files = new List<ManifestFile>(documents.Count);
        long total = 0;
        foreach (var document in documents)
        {
            Require(document is not null, "files");
            var file = this.BuildFile(document!);

            // Each size is at most MaxFileBytes, and the total is checked on every step, so it cannot overflow.
            total += file.Size;
            if (total > MaxTotalBytes)
            {
                throw Reject(ManifestRejectionReason.LimitsExceeded, "The files are larger than 8 GB together.");
            }

            files.Add(file);
        }

        return files;
    }

    private ManifestFile BuildFile(ManifestDocument.File document)
    {
        if (!ManifestPath.TryCreate(document.Path, out var path, out var rejection))
        {
            throw Reject(ManifestRejectionReason.InvalidPath, $"'{document.Path}': {rejection}.");
        }

        var stored = document.Object;
        Require(document.Size >= 0 && stored.PackedSize >= 0, "files.size");
        Require(stored.Offset >= 0, "files.object.offset");
        if (document.Size > this._limits.MaxFileBytes || stored.PackedSize > this._limits.MaxFileBytes)
        {
            throw Reject(ManifestRejectionReason.LimitsExceeded, $"'{path}' is larger than the limit.");
        }

        var kind = document.Kind switch
        {
            "data" => FileKind.Data,
            "critical" => FileKind.Critical,
            "executable" => FileKind.Executable,
            _ => throw Malformed($"Unknown kind of '{path}'."),
        };
        var encoding = stored.Encoding switch
        {
            "identity" => ObjectEncoding.Identity,
            "zstd" => ObjectEncoding.Zstd,
            _ => throw Malformed($"Unknown encoding of '{path}'."),
        };
        var hash = ParseHash(document.Sha256, "files.sha256");
        var packedHash = ParseHash(stored.PackedSha256, "files.object.packedSha256");

        // R4
        if (encoding == ObjectEncoding.Identity && (packedHash != hash || stored.PackedSize != document.Size))
        {
            throw Reject(ManifestRejectionReason.InconsistentFile, $"'{path}' is stored as is, but its stored data differs.");
        }

        // R5: a program must be executable; for a script, critical is enough.
        if (kind != FileKind.Executable
            && CodeExtensions.IsForbiddenAsData(path.Value)
            && !(kind == FileKind.Critical && CodeExtensions.IsScriptAllowedAsCritical(path.Value)))
        {
            throw Reject(ManifestRejectionReason.InconsistentFile, $"'{path}' is code, so it cannot have the kind '{document.Kind}'.");
        }

        var packHash = ParseHash(stored.Pack, "files.object.pack");
        return new ManifestFile(path, document.Size, hash, new ManifestObject(packHash, stored.Offset, stored.PackedSize, packedHash, encoding), kind);
    }
}
