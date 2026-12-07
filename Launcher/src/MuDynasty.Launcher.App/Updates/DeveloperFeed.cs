// <copyright file="DeveloperFeed.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

using System.IO;

/// <summary>
/// "--dev-feed &lt;folder&gt;": a folder written by <c>Pack-Launcher.ps1</c> which replaces the feed of the manifest.
/// The update is still accepted only with the version and the hash of the manifest. Only a Debug build accepts it.
/// </summary>
internal static class DeveloperFeed
{
    /// <summary>The name of the option.</summary>
    public const string Argument = "--dev-feed";

    /// <summary>Reads the command line.</summary>
    /// <param name="args">The arguments.</param>
    /// <param name="debugBuild">Whether this build may use a developer feed.</param>
    /// <returns>The full path of the folder, or <see langword="null"/> without the option.</returns>
    /// <exception cref="ArgumentException">When the build does not allow it or the folder is missing.</exception>
    public static string? Parse(IReadOnlyList<string> args, bool debugBuild)
    {
        ArgumentNullException.ThrowIfNull(args);
        for (var i = 0; i < args.Count; i++)
        {
            if (args[i] != Argument)
            {
                continue;
            }

            if (!debugBuild)
            {
                throw new ArgumentException($"{Argument} only works in a Debug build.");
            }

            return i + 1 < args.Count && !string.IsNullOrWhiteSpace(args[i + 1]) && !args[i + 1].StartsWith("--", StringComparison.Ordinal)
                ? Path.GetFullPath(args[i + 1])
                : throw new ArgumentException($"{Argument} needs a folder.");
        }

        return null;
    }
}
