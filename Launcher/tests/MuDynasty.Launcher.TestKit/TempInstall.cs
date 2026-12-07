// <copyright file="TempInstall.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

using MuDynasty.Launcher.Core.Storage;

/// <summary>A temporary installation which is deleted when disposed.</summary>
public sealed class TempInstall : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="TempInstall"/> class with an empty layout.</summary>
    public TempInstall()
    {
        this.Root = Path.Combine(Path.GetTempPath(), "mu-dynasty-tests", Guid.NewGuid().ToString("N"));
        this.Layout = new InstallLayout(Path.Combine(this.Root, "install"));
        this.Layout.EnsureCreated();
    }

    /// <summary>Initializes a new instance of the <see cref="TempInstall"/> class with game files.</summary>
    /// <param name="gameFiles">The relative paths and contents.</param>
    public TempInstall(IEnumerable<(string Path, byte[] Content)> gameFiles)
        : this()
    {
        ArgumentNullException.ThrowIfNull(gameFiles);
        foreach (var (path, content) in gameFiles)
        {
            this.WriteGameFile(path, content);
        }
    }

    /// <summary>Gets the temporary folder, which contains the install root and may hold "outside" files of a test.</summary>
    public string Root { get; }

    /// <summary>Gets the installation layout.</summary>
    public InstallLayout Layout { get; }

    /// <summary>Gets the full path of a game file.</summary>
    /// <param name="relativePath">The path with '/' separators.</param>
    /// <returns>The full path.</returns>
    public string GamePath(string relativePath)
    {
        ArgumentNullException.ThrowIfNull(relativePath);
        return Path.Combine(this.Layout.GameDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }

    /// <summary>Writes a game file, creating its folders.</summary>
    /// <param name="relativePath">The path.</param>
    /// <param name="content">The content.</param>
    public void WriteGameFile(string relativePath, byte[] content)
    {
        var path = this.GamePath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, content);
    }

    /// <summary>Reads all game files.</summary>
    /// <returns>The contents by relative path with '/' separators.</returns>
    public IReadOnlyDictionary<string, byte[]> SnapshotGame()
        => Directory.EnumerateFiles(this.Layout.GameDirectory, "*", SearchOption.AllDirectories).ToDictionary(
            path => Path.GetRelativePath(this.Layout.GameDirectory, path).Replace(Path.DirectorySeparatorChar, '/'),
            File.ReadAllBytes,
            StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public void Dispose()
    {
        if (Directory.Exists(this.Root))
        {
            Delete(new DirectoryInfo(this.Root));
        }
    }

    // Links are removed without following them, and read-only files are deleted too.
    private static void Delete(DirectoryInfo directory)
    {
        foreach (var entry in directory.EnumerateFileSystemInfos())
        {
            if (entry is DirectoryInfo child && !child.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                Delete(child);
            }
            else
            {
                if (!entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    entry.Attributes = FileAttributes.Normal;
                }

                entry.Delete();
            }
        }

        directory.Delete();
    }
}
