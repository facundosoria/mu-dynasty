// <copyright file="FolderQuarantine.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using MuDynasty.Launcher.Core.Storage;

/// <summary>
/// Keeps isolated files in state\quarantine\&lt;id&gt;\: the file or folder as "content" and its description as
/// entry.json. No link is followed, and nothing outside of the installation is moved or deleted.
/// </summary>
internal sealed partial class FolderQuarantine : IQuarantine
{
    /// <summary>The name of the isolated file or folder, which cannot be started by a double click.</summary>
    public const string ContentName = "content";

    /// <summary>The name of the description of an entry.</summary>
    public const string DocumentName = "entry.json";

    private const string IdTimeFormat = "yyyyMMdd'T'HHmmss";
    private const string IdCharacters = "abcdefghijklmnopqrstuvwxyz0123456789";
    private const int IdRandomLength = 6;
    private const int MaxDocumentBytes = 64 * 1024;

    private static readonly EnumerationOptions AllEntries = new() { AttributesToSkip = 0, IgnoreInaccessible = false };

    private readonly TimeProvider _timeProvider;
    private readonly Func<string> _idSuffix;

    /// <summary>Initializes a new instance of the <see cref="FolderQuarantine"/> class.</summary>
    /// <param name="timeProvider">The clock.</param>
    public FolderQuarantine(TimeProvider timeProvider)
        : this(timeProvider, () => RandomNumberGenerator.GetString(IdCharacters, IdRandomLength))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FolderQuarantine"/> class.</summary>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="idSuffix">The source of the random part of an id, which tests make repeat.</param>
    internal FolderQuarantine(TimeProvider timeProvider, Func<string> idSuffix)
    {
        this._timeProvider = timeProvider;
        this._idSuffix = idSuffix;
    }

    /// <inheritdoc />
    /// <exception cref="NotSupportedException">
    /// For a finding with <see cref="ExtraFileReason.CaseSensitiveDirectory"/>: the launcher neither removes the
    /// mark of a folder nor chooses between two names which differ only in case. Nothing is changed.
    /// </exception>
    public ValueTask<QuarantineEntry> IsolateAsync(
        InstallLayout layout, ExtraFileFinding finding, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(finding);
        return new ValueTask<QuarantineEntry>(Task.Run(() => this.Isolate(layout, finding), cancellationToken));
    }

    /// <inheritdoc />
    public ValueTask<IReadOnlyList<QuarantineEntry>> ListAsync(InstallLayout layout, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return new ValueTask<IReadOnlyList<QuarantineEntry>>(
            Task.Run<IReadOnlyList<QuarantineEntry>>(() => List(layout, cancellationToken), cancellationToken));
    }

    /// <inheritdoc />
    public ValueTask DeleteAsync(InstallLayout layout, QuarantineEntry entry, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(entry);
        return new ValueTask(Task.Run(() => Delete(layout, entry.Id), cancellationToken));
    }

    private static List<QuarantineEntry> List(InstallLayout layout, CancellationToken cancellationToken)
    {
        var entries = new List<QuarantineEntry>();
        var quarantine = ExtendedPath.From(layout.QuarantineDirectory);
        if (!IsExistingRealDirectory(ExtendedPath.From(layout.StateDirectory)) || !IsExistingRealDirectory(quarantine))
        {
            return entries;
        }

        foreach (var directory in new DirectoryInfo(quarantine).EnumerateDirectories("*", AllEntries))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!directory.Attributes.HasFlag(FileAttributes.ReparsePoint)
                && IdPattern().IsMatch(directory.Name)
                && ReadDocument(ExtendedPath.Append(directory.FullName, DocumentName)) is { } document
                && document.Id == directory.Name)
            {
                entries.Add(ToEntry(document));
            }
        }

        entries.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));
        return entries;
    }

    private static void Delete(InstallLayout layout, string id)
    {
        if (!IdPattern().IsMatch(id))
        {
            throw new ArgumentException("The entry has no valid quarantine id.", nameof(id));
        }

        var state = ExtendedPath.From(layout.StateDirectory);
        var quarantine = ExtendedPath.From(layout.QuarantineDirectory);
        if (!IsExistingRealDirectory(state)
            || !IsExistingRealDirectory(quarantine)
            || !Path.Exists(ExtendedPath.Append(quarantine, id)))
        {
            return;
        }

        var rootFinal = PinnedHandle.ResolveDirectory(ExtendedPath.From(layout.Root));
        var quarantineFinal = QuarantineFinalPath(layout, rootFinal);
        using var pinned = PinnedHandle.PinDirectory(quarantine, quarantineFinal);
        DeleteTree(ExtendedPath.Append(quarantine, id), ExtendedPath.Append(quarantineFinal, id));
    }

    // Deletes bottom-up through handles. A link is deleted as it is: its target is never opened.
    private static void DeleteTree(string path, string expectedFinalPath)
    {
        using var handle = PinnedHandle.OpenForChange(path, expectedFinalPath);
        var attributes = handle.Attributes;
        if (attributes.HasFlag(FileAttributes.Directory) && !attributes.HasFlag(FileAttributes.ReparsePoint))
        {
            foreach (var child in Directory.EnumerateFileSystemEntries(path, "*", AllEntries).ToList())
            {
                var name = Path.GetFileName(child);
                DeleteTree(ExtendedPath.Append(path, name), ExtendedPath.Append(expectedFinalPath, name));
            }
        }

        handle.ClearReadOnly();
        handle.DeleteOnClose();
    }

    private static string QuarantineFinalPath(InstallLayout layout, string rootFinal)
        => ExtendedPath.Append(rootFinal, Path.GetRelativePath(layout.Root, layout.QuarantineDirectory));

    private static bool IsExistingRealDirectory(string path)
    {
        var directory = new DirectoryInfo(path);
        if (!directory.Exists)
        {
            return false;
        }

        return directory.Attributes.HasFlag(FileAttributes.ReparsePoint)
            ? throw new IOException($"The folder '{directory.Name}' is a link; the quarantine is not used through it.")
            : true;
    }

    private static void EnsureRealDirectory(string path)
    {
        if (!IsExistingRealDirectory(path))
        {
            Directory.CreateDirectory(path);
        }
    }

    // A stream finding names "path:stream"; no segment of a game path can contain ':' or '\'.
    private static (string Path, string? Stream) ParseTarget(ExtraFileFinding finding)
    {
        var path = finding.RelativePath;
        string? stream = null;
        if (finding.Reason == ExtraFileReason.AlternateDataStream)
        {
            var colon = path.IndexOf(':', StringComparison.Ordinal);
            if (colon < 0 || colon == path.Length - 1)
            {
                throw new ArgumentException("A stream finding names the file and the stream.", nameof(finding));
            }

            stream = path[(colon + 1)..];
            path = path[..colon];
        }

        var isValid = path == ExtraFileInspector.GameDirectoryPath
            || path.Split('/').All(segment => segment is not ("" or "." or ".."));
        if (!isValid || path.AsSpan().ContainsAny('\\', ':') || (stream?.AsSpan().ContainsAny('\\', '/', ':') ?? false))
        {
            throw new ArgumentException("The finding does not name a path of the game folder.", nameof(finding));
        }

        return (path, stream);
    }

    private static string? ReadLinkTarget(string path, FileAttributes attributes)
    {
        FileSystemInfo info = attributes.HasFlag(FileAttributes.Directory) ? new DirectoryInfo(path) : new FileInfo(path);
        return info.LinkTarget;
    }

    // The size of a folder counts its files and never what a link inside of it points to.
    private static long Measure(string path, FileAttributes attributes)
    {
        if (!attributes.HasFlag(FileAttributes.Directory))
        {
            return new FileInfo(path).Length;
        }

        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint,
            IgnoreInaccessible = false,
        };
        return new DirectoryInfo(path).EnumerateFiles("*", options).Sum(file => file.Length);
    }

    private static void WriteDocument(string entryDirectory, QuarantineDocument document)
        => File.WriteAllBytes(
            ExtendedPath.Append(entryDirectory, DocumentName),
            JsonSerializer.SerializeToUtf8Bytes(document, QuarantineJsonContext.Default.QuarantineDocument));

    private static QuarantineDocument? ReadDocument(string path)
    {
        try
        {
            var file = new FileInfo(path);
            return file.Exists && file.Length <= MaxDocumentBytes && !file.Attributes.HasFlag(FileAttributes.ReparsePoint)
                ? JsonSerializer.Deserialize(File.ReadAllBytes(path), QuarantineJsonContext.Default.QuarantineDocument)
                : null;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            // A damaged description hides its entry; it never stops the listing of the others.
            return null;
        }
    }

    private static QuarantineEntry ToEntry(QuarantineDocument document)
        => new(document.Id, document.OriginalRelativePath, document.Reason, document.MovedAt, document.Size);

    [GeneratedRegex(@"^[0-9]{8}T[0-9]{6}-[a-z0-9]{6}\z", RegexOptions.CultureInvariant)]
    private static partial Regex IdPattern();

    private QuarantineEntry Isolate(InstallLayout layout, ExtraFileFinding finding)
    {
        if (finding.Reason == ExtraFileReason.CaseSensitiveDirectory)
        {
            throw new NotSupportedException(
                $"'{finding.RelativePath}' cannot be isolated: the case sensitivity has to be removed by the user.");
        }

        var (relative, stream) = ParseTarget(finding);
        var rootFinal = PinnedHandle.ResolveDirectory(ExtendedPath.From(layout.Root));
        var game = ExtendedPath.From(layout.GameDirectory);
        var gameFinal = ExtendedPath.Append(rootFinal, Path.GetRelativePath(layout.Root, layout.GameDirectory));
        var isGame = relative == ExtraFileInspector.GameDirectoryPath;
        var source = isGame ? game : ExtendedPath.Append(game, relative);
        var sourceFinal = isGame ? gameFinal : ExtendedPath.Append(gameFinal, relative);

        var quarantine = ExtendedPath.From(layout.QuarantineDirectory);
        EnsureRealDirectory(ExtendedPath.From(layout.StateDirectory));
        EnsureRealDirectory(quarantine);
        var quarantineFinal = QuarantineFinalPath(layout, rootFinal);
        using var pinnedQuarantine = PinnedHandle.PinDirectory(quarantine, quarantineFinal);

        // A stream is removed from a file which stays; everything else is moved or removed itself.
        using var item = stream is null
            ? PinnedHandle.OpenForChange(source, sourceFinal)
            : PinnedHandle.PinForAttributes(source, sourceFinal);
        var attributes = item.Attributes;
        var isLink = attributes.HasFlag(FileAttributes.ReparsePoint);
        if (isLink ? stream is not null : finding.Reason == ExtraFileReason.ReparsePoint || (isGame && stream is null))
        {
            throw new IOException($"'{relative}' changed since it was inspected.");
        }

        var movedAt = this._timeProvider.GetUtcNow();
        var id = $"{movedAt.UtcDateTime.ToString(IdTimeFormat, CultureInfo.InvariantCulture)}-{this._idSuffix()}";
        var entryDirectory = ExtendedPath.Append(quarantine, id);
        var entryFinal = ExtendedPath.Append(quarantineFinal, id);

        // An entry is always a new folder: an existing one is neither overwritten nor removed after a failure.
        if (Path.Exists(entryDirectory))
        {
            throw new IOException($"The quarantine entry '{id}' already exists.");
        }

        Directory.CreateDirectory(entryDirectory);
        try
        {
            using var pinnedEntry = PinnedHandle.PinDirectory(entryDirectory, entryFinal);
            var content = ExtendedPath.Append(entryDirectory, ContentName);
            var document = new QuarantineDocument(id, finding.RelativePath, finding.Reason, movedAt, 0, null);
            if (stream is not null)
            {
                using (var data = PinnedHandle.OpenStream($"{source}:{stream}"))
                {
                    document = document with { Size = data.CopyTo(content) };
                    WriteDocument(entryDirectory, document);

                    // The read-only attribute belongs to the file and also protects its streams.
                    data.ClearReadOnly();
                    data.DeleteOnClose();
                }

                // The file stays, so it gets its attributes back once the stream is gone.
                item.SetAttributes(attributes);
            }
            else if (isLink)
            {
                document = document with { LinkTarget = ReadLinkTarget(source, attributes) };
                WriteDocument(entryDirectory, document);
                item.ClearReadOnly();
                item.DeleteOnClose();
            }
            else
            {
                // The description is written first, so an interrupted move never leaves an unlisted file.
                document = document with { Size = Measure(source, attributes) };
                WriteDocument(entryDirectory, document);
                item.MoveTo(content);
            }

            return ToEntry(document);
        }
        catch
        {
            DeleteTree(entryDirectory, entryFinal);
            throw;
        }
    }
}
