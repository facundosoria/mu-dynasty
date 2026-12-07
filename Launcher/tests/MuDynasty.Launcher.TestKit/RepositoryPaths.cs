// <copyright file="RepositoryPaths.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

/// <summary>Locates the source folders from a test run.</summary>
public static class RepositoryPaths
{
    private const string SolutionName = "MuDynasty.Launcher.sln";

    /// <summary>Gets the Launcher folder, found above the test binaries.</summary>
    public static string LauncherRoot { get; } = FindLauncherRoot();

    /// <summary>Gets Launcher\contracts.</summary>
    public static string Contracts => Path.Combine(LauncherRoot, "contracts");

    /// <summary>Gets Launcher\contracts\vectors.</summary>
    public static string Vectors => Path.Combine(Contracts, "vectors");

    private static string FindLauncherRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionName)))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException($"No folder above '{AppContext.BaseDirectory}' contains {SolutionName}.");
    }
}
