// <copyright file="SafePath.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

/// <summary>
/// File operations which never follow a reparse point below the install root and never leave it.
/// The root itself and its parents may be links, because the player chooses that folder.
/// </summary>
internal static class SafePath
{
    /// <summary>Checks that a path stays inside the root and that no existing part below the root is a link.</summary>
    /// <param name="root">The install root.</param>
    /// <param name="path">The path to check; it does not have to exist.</param>
    /// <returns>The normalized full path.</returns>
    /// <exception cref="UnsafePathException">When the path leaves the root or goes through a reparse point.</exception>
    public static string Ensure(string root, string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(root);
        ArgumentException.ThrowIfNullOrEmpty(path);

        var fullRoot = Path.GetFullPath(root);
        if (!Path.EndsInDirectorySeparator(fullRoot))
        {
            fullRoot += Path.DirectorySeparatorChar;
        }

        var fullPath = Path.GetFullPath(path);
        if (!fullPath.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnsafePathException(Path.GetFileName(fullPath), "is outside the installation");
        }

        var current = fullRoot;
        foreach (var segment in fullPath[fullRoot.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);

            // A missing entry reports -1; a link reports its own attributes, also when its target is missing.
            var attributes = new FileInfo(current).Attributes;
            if ((int)attributes == -1)
            {
                break;
            }

            if (attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                throw new UnsafePathException(current[fullRoot.Length..], "is a link");
            }
        }

        return fullPath;
    }

    /// <summary>Deletes a file if it exists, even if it is read-only.</summary>
    /// <param name="root">The install root.</param>
    /// <param name="path">The file.</param>
    public static void DeleteFile(string root, string path)
    {
        var fullPath = Ensure(root, path);
        if (File.Exists(fullPath))
        {
            CacheFile.DeleteName(fullPath);
        }
    }

    /// <summary>Deletes a folder with its content. Links inside it are removed without following them.</summary>
    /// <param name="root">The install root.</param>
    /// <param name="directory">The folder.</param>
    public static void DeleteTree(string root, string directory)
    {
        var fullPath = Ensure(root, directory);
        if (Directory.Exists(fullPath))
        {
            Delete(new DirectoryInfo(fullPath));
        }
    }

    /// <summary>Removes a folder which holds nothing but empty folders.</summary>
    /// <param name="root">The install root.</param>
    /// <param name="directory">The folder; nothing happens if there is none.</param>
    /// <exception cref="IOException">When the folder holds a file or a link.</exception>
    public static void RemoveEmptyTree(string root, string directory)
    {
        var fullPath = Ensure(root, directory);
        if (!Directory.Exists(fullPath))
        {
            return;
        }

        foreach (var child in Directory.GetDirectories(fullPath))
        {
            RemoveEmptyTree(root, child);
        }

        Directory.Delete(fullPath);
    }

    /// <summary>Removes the empty parent folders of a path, up to but without a base folder.</summary>
    /// <param name="root">The install root.</param>
    /// <param name="baseDirectory">The folder which always stays.</param>
    /// <param name="path">A path below the base folder.</param>
    public static void RemoveEmptyParents(string root, string baseDirectory, string path)
    {
        var stop = Path.GetFullPath(baseDirectory);
        var parent = Path.GetDirectoryName(Path.GetFullPath(path));
        while (parent is not null && parent.Length > stop.Length)
        {
            if (Directory.Exists(parent))
            {
                Ensure(root, parent);
                if (Directory.EnumerateFileSystemEntries(parent).Any())
                {
                    return;
                }

                Directory.Delete(parent);
            }

            parent = Path.GetDirectoryName(parent);
        }
    }

    private static void Delete(DirectoryInfo directory)
    {
        foreach (var entry in directory.EnumerateFileSystemInfos())
        {
            var isLink = entry.Attributes.HasFlag(FileAttributes.ReparsePoint);
            if (entry is DirectoryInfo child && !isLink)
            {
                Delete(child);
                continue;
            }

            if (!isLink && entry is FileInfo)
            {
                CacheFile.DeleteName(entry.FullName);
                continue;
            }

            entry.Delete();
        }

        directory.Delete();
    }
}
