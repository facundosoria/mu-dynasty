// <copyright file="ExtraFileInspector.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

using System.IO.Enumeration;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Storage;

/// <summary>Walks the game folder and classifies everything which the manifest does not list.</summary>
internal sealed class ExtraFileInspector : IExtraFileInspector
{
    /// <summary>The relative path which names the game folder itself.</summary>
    public const string GameDirectoryPath = ".";

    private const string RedirectionSuffix = ".local";

    private static readonly EnumerationOptions WalkOptions = new()
    {
        RecurseSubdirectories = true,
        AttributesToSkip = 0,
        IgnoreInaccessible = false,
    };

    /// <inheritdoc />
    public ValueTask<IReadOnlyList<ExtraFileFinding>> InspectAsync(
        InstallLayout layout, VerifiedManifest manifest, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(manifest);
        return new ValueTask<IReadOnlyList<ExtraFileFinding>>(
            Task.Run<IReadOnlyList<ExtraFileFinding>>(
                () => Inspect(layout, manifest.Manifest, cancellationToken), cancellationToken));
    }

    private static List<ExtraFileFinding> Inspect(
        InstallLayout layout, ClientManifest manifest, CancellationToken cancellationToken)
    {
        var root = ExtendedPath.From(layout.GameDirectory);
        var findings = new List<ExtraFileFinding>();
        FileAttributes rootAttributes;
        try
        {
            rootAttributes = File.GetAttributes(root);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return findings;
        }

        if (rootAttributes.HasFlag(FileAttributes.ReparsePoint))
        {
            findings.Add(new ExtraFileFinding(GameDirectoryPath, ExtraFileAction.Block, ExtraFileReason.ReparsePoint));
            return findings;
        }

        var manifestFolders = ListFolders(manifest);
        AddStreams(findings, root, GameDirectoryPath);
        if (CaseSensitivity.IsMarked(root))
        {
            findings.Add(CaseSensitive(GameDirectoryPath));
        }

        var walk = new FileSystemEnumerable<Entry>(
            root,
            (ref FileSystemEntry entry) => new Entry(
                RelativePath(root, entry.ToFullPath()), entry.IsDirectory, entry.Attributes),
            WalkOptions)
        {
            // Links are reported but never entered, and a redirection folder is reported as a whole.
            ShouldRecursePredicate = (ref FileSystemEntry entry) =>
                !entry.Attributes.HasFlag(FileAttributes.ReparsePoint)
                && (!IsRedirectionName(entry.FileName) || manifestFolders.Contains(RelativePath(root, entry.ToFullPath()))),
        };

        // The whole folder is read first, because a twin of a name may come at any later point.
        var entries = new List<Entry>();
        foreach (var entry in walk)
        {
            cancellationToken.ThrowIfCancellationRequested();
            entries.Add(entry);
        }

        var twins = CaseSensitivity.FindTwins(entries.Select(entry => entry.RelativePath));
        var listed = new ListedFileMatches(manifest);
        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Classify(findings, root, entry, twins.Contains(entry.RelativePath), listed, manifest.Integrity, manifestFolders);
        }

        // Only now is it known which files share the name of a listed file.
        foreach (var relative in listed.Impostors())
        {
            cancellationToken.ThrowIfCancellationRequested();
            ClassifyExtra(findings, ExtendedPath.Append(root, relative), relative, isDirectory: false, manifest.Integrity);
        }

        return findings;
    }

    private static void Classify(
        List<ExtraFileFinding> findings,
        string root,
        Entry entry,
        bool hasTwin,
        ListedFileMatches listed,
        IntegrityPolicy policy,
        HashSet<string> manifestFolders)
    {
        var relative = entry.RelativePath;
        if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
        {
            findings.Add(new ExtraFileFinding(relative, ExtraFileAction.Block, ExtraFileReason.ReparsePoint));
            return;
        }

        var fullPath = ExtendedPath.Append(root, relative);

        // The streams come before their file, so that isolating in order never loses one of them.
        AddStreams(findings, fullPath, relative);

        if (hasTwin || (entry.IsDirectory && CaseSensitivity.IsMarked(fullPath)))
        {
            findings.Add(CaseSensitive(relative));
            return;
        }

        var isListed = entry.IsDirectory ? manifestFolders.Contains(relative) : listed.TryAdd(relative);
        if (!isListed)
        {
            ClassifyExtra(findings, fullPath, relative, entry.IsDirectory, policy);
        }
    }

    private static ExtraFileFinding CaseSensitive(string relative)
        => new(relative, ExtraFileAction.Block, ExtraFileReason.CaseSensitiveDirectory);

    private static void ClassifyExtra(
        List<ExtraFileFinding> findings, string fullPath, string relative, bool isDirectory, IntegrityPolicy policy)
    {
        if (IsRedirectionName(relative))
        {
            findings.Add(new ExtraFileFinding(relative, ExtraFileAction.Block, ExtraFileReason.DllRedirection));
            return;
        }

        if (!isDirectory && ClassifyFile(fullPath, relative, policy) is { } finding)
        {
            findings.Add(finding);
        }
    }

    private static ExtraFileFinding? ClassifyFile(string fullPath, string relative, IntegrityPolicy policy)
    {
        if (Matches(policy.AllowedExtraFiles, relative))
        {
            return new ExtraFileFinding(relative, ExtraFileAction.Ignore, ExtraFileReason.Allowed);
        }

        if (Matches(policy.BlockedExtraPatterns, relative))
        {
            return new ExtraFileFinding(relative, ExtraFileAction.Block, ExtraFileReason.BlockedPattern);
        }

        bool isExecutable;
        try
        {
            isExecutable = HasExecutableHeader(fullPath);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            // Deleted while the folder was walked.
            return null;
        }

        if (isExecutable)
        {
            return new ExtraFileFinding(relative, ExtraFileAction.Block, ExtraFileReason.PortableExecutable);
        }

        return Matches(policy.QuarantineExtraPatterns, relative)
            ? new ExtraFileFinding(relative, ExtraFileAction.Quarantine, ExtraFileReason.UnlistedData)
            : new ExtraFileFinding(relative, ExtraFileAction.Warn, ExtraFileReason.Unknown);
    }

    private static bool HasExecutableHeader(string fullPath)
    {
        var magic = "MZ"u8;
        Span<byte> header = stackalloc byte[magic.Length];
        using var stream = new FileStream(
            fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, bufferSize: 1);
        var read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
        return header[..read].SequenceEqual(magic);
    }

    private static void AddStreams(List<ExtraFileFinding> findings, string fullPath, string relative)
    {
        foreach (var stream in NamedStreams.List(fullPath))
        {
            if (!IsDownloadMark($"{fullPath}:{stream}", stream))
            {
                findings.Add(new ExtraFileFinding($"{relative}:{stream}", ExtraFileAction.Block, ExtraFileReason.AlternateDataStream));
            }
        }
    }

    // The mark stays where it is: it changes nothing about how the launcher starts the game.
    private static bool IsDownloadMark(string streamPath, string name)
    {
        if (!string.Equals(name, ZoneIdentifierStream.Name, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        try
        {
            return ZoneIdentifierStream.IsValidFile(streamPath);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            // Deleted while the folder was walked.
            return true;
        }
    }

    private static HashSet<string> ListFolders(ClientManifest manifest)
    {
        var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in manifest.Files)
        {
            var path = file.Path.Value;
            for (var slash = path.IndexOf('/', StringComparison.Ordinal);
                slash >= 0;
                slash = path.IndexOf('/', slash + 1))
            {
                folders.Add(path[..slash]);
            }
        }

        return folders;
    }

    private static bool Matches(IReadOnlyList<PathGlob> globs, string relative) => globs.Any(glob => glob.IsMatch(relative));

    private static bool IsRedirectionName(ReadOnlySpan<char> name)
        => name.EndsWith(RedirectionSuffix, StringComparison.OrdinalIgnoreCase);

    private static string RelativePath(string root, string fullPath) => fullPath[(root.Length + 1)..].Replace('\\', '/');

    private readonly record struct Entry(string RelativePath, bool IsDirectory, FileAttributes Attributes);
}
