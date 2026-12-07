// <copyright file="UninstallCleanup.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

using System.Diagnostics.CodeAnalysis;
using System.IO;
using MuDynasty.Launcher.App.Composition;

/// <summary>
/// What uninstalling does with the data of the launcher (ADR-L005): it asks whether the folder with the game, the
/// state and the cache goes too, and keeps it unless the player says yes. It never touches another folder, so the
/// settings of the game (%APPDATA%\MuMain) and a game folder which the player chose elsewhere stay.
/// </summary>
internal static class UninstallCleanup
{
    private const string DevInstallSuffix = " Dev";

    // The state goes first: if the time of the hook ends, what is left is adopted by a new installation.
    private static readonly string[] FirstFolders = ["state", "cache"];

    /// <summary>Gets the folder of the data of a build.</summary>
    /// <param name="environment">The build and the folders.</param>
    /// <returns>The folder; a Debug build has its own.</returns>
    public static string DataFolderOf(AppEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        var name = LauncherDefaults.InstallFolderName + (environment.DebugBuild ? DevInstallSuffix : string.Empty);
        return Path.Combine(environment.LocalApplicationData, name);
    }

    /// <summary>Asks and, only after a yes, removes the data folder. Never throws: the uninstall goes on.</summary>
    /// <param name="dataFolder">The folder.</param>
    /// <param name="ask">Asks the player about the folder; <see langword="false"/> also without an answer.</param>
    /// <returns>Whether the folder was removed.</returns>
    [SuppressMessage("Design", "CA1031", Justification = "A hook of the uninstaller has nobody to report to; the data then stays.")]
    public static bool Run(string dataFolder, Func<string, bool> ask)
    {
        ArgumentException.ThrowIfNullOrEmpty(dataFolder);
        ArgumentNullException.ThrowIfNull(ask);
        try
        {
            var folder = new DirectoryInfo(dataFolder);
            if (!folder.Exists || !ask(folder.FullName))
            {
                return false;
            }

            if (!IsLink(folder))
            {
                foreach (var name in FirstFolders)
                {
                    var child = new DirectoryInfo(Path.Combine(folder.FullName, name));
                    if (child.Exists)
                    {
                        Remove(child);
                    }
                }
            }

            Remove(folder);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static bool IsLink(FileSystemInfo entry) => (entry.Attributes & FileAttributes.ReparsePoint) != 0;

    // Removes a tree without ever going through a link: of a junction or symbolic link only the link goes.
    // One entry which cannot be removed does not keep the others.
    private static void Remove(DirectoryInfo folder)
    {
        if (!IsLink(folder))
        {
            foreach (var entry in folder.EnumerateFileSystemInfos())
            {
                try
                {
                    if (entry is DirectoryInfo child)
                    {
                        Remove(child);
                    }
                    else
                    {
                        // The attributes of a link to a file belong to its target, which stays untouched.
                        if (!IsLink(entry))
                        {
                            entry.Attributes = FileAttributes.Normal;
                        }

                        entry.Delete();
                    }
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    // The folder cannot be removed afterwards, which the caller reports.
                }
            }
        }

        folder.Delete(recursive: false);
    }
}
