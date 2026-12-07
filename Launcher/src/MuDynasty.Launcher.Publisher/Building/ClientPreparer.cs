// <copyright file="ClientPreparer.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Building;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Publisher.Filtering;
using MuDynasty.Launcher.Publisher.Gate;
using MuDynasty.Launcher.Publisher.Rules;

/// <summary>Filters a version folder, checks its programs and gives every file its hash and kind.</summary>
internal static class ClientPreparer
{
    /// <summary>The most bytes of critical files before the publisher warns, as they are hashed on every start.</summary>
    public const long CriticalBudgetBytes = 64L * 1024 * 1024;

    /// <summary>Prepares the files of a version. The folder is only read.</summary>
    /// <param name="source">The version folder.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The files, ordered by path.</returns>
    public static async Task<IReadOnlyList<PreparedFile>> PrepareAsync(string source, PublishRules rules, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(source))
        {
            throw PublisherException.Usage($"The version folder does not exist: {source}");
        }

        var files = PublishFilter.Apply(source, rules).ToList();
        var template = files.FindIndex(file => file.Path.Value.Equals(ConfigTemplate.FileName, StringComparison.OrdinalIgnoreCase));
        if (template < 0)
        {
            throw PublisherException.Rejected($"The version has no {ConfigTemplate.FileName}, which names the user folder of the client.");
        }

        var content = await files[template].ReadAsync(cancellationToken).ConfigureAwait(false);
        files[template] = files[template] with { Replacement = ConfigTemplate.SetClientName(content, rules.UserFolderName) };

        var critical = rules.Critical.Select(PathGlob.Parse).ToList();
        var prepared = new PreparedFile[files.Count];
        var parallel = new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken };
        await Parallel.ForEachAsync(Enumerable.Range(0, files.Count), parallel, async (index, token) =>
        {
            var file = files[index];
            var path = file.Path.Value;
            var kind = KindOf(path, critical);
            if (kind == FileKind.Executable)
            {
                // Read once, so that the hash describes exactly the bytes which were scanned.
                var bytes = await file.ReadAsync(token).ConfigureAwait(false);
                if (ControlSocketScanner.Contains(bytes))
                {
                    throw PublisherException.Rejected(
                        $"{path} contains '{ControlSocketScanner.Marker}': the developer control socket is compiled in.");
                }

                prepared[index] = new PreparedFile(file, bytes.Length, Hashes.Of(bytes), kind);
            }
            else if (file.Replacement is { } replacement)
            {
                prepared[index] = new PreparedFile(file, replacement.Length, Hashes.Of(replacement), kind);
            }
            else
            {
                var (hash, length) = await Hashes.OfFileAsync(file.FullPath, token).ConfigureAwait(false);
                prepared[index] = new PreparedFile(file, length, hash, kind);
            }
        }).ConfigureAwait(false);

        var entry = prepared.FirstOrDefault(file => file.Path.Value.Equals(rules.Entry, StringComparison.OrdinalIgnoreCase));
        if (entry is not { Kind: FileKind.Executable })
        {
            throw PublisherException.Rejected($"The entry program '{rules.Entry}' is not among the published files.");
        }

        return prepared;
    }

    // CodeExtensions is the rule of the readers: programs are executable, and scripts are at least critical.
    private static FileKind KindOf(string path, IReadOnlyList<PathGlob> critical)
    {
        if (CodeExtensions.IsScriptAllowedAsCritical(path))
        {
            return FileKind.Critical;
        }

        if (CodeExtensions.IsForbiddenAsData(path))
        {
            return FileKind.Executable;
        }

        return critical.Any(glob => glob.IsMatch(path)) ? FileKind.Critical : FileKind.Data;
    }
}
