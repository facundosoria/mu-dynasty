// <copyright file="ExtendedPath.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

/// <summary>
/// Builds extended-length paths ("\\?\"). Windows takes them literally, so a file whose name ends with a dot
/// or a space, or is a device name, is opened as itself and not as another file.
/// </summary>
internal static class ExtendedPath
{
    private const string Prefix = @"\\?\";
    private const string UncPrefix = @"\\?\UNC\";
    private const string NetworkPrefix = @"\\";

    /// <summary>Gets the extended form of a path.</summary>
    /// <param name="path">A path which can be normalized by Windows.</param>
    /// <returns>The full extended path, without a separator at its end.</returns>
    public static string From(string path)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        if (full.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return full;
        }

        return full.StartsWith(NetworkPrefix, StringComparison.Ordinal)
            ? string.Concat(UncPrefix, full.AsSpan(NetworkPrefix.Length))
            : Prefix + full;
    }

    /// <summary>Appends relative segments without normalizing them.</summary>
    /// <param name="root">An extended path.</param>
    /// <param name="relativePath">A path with '/' separators.</param>
    /// <returns>The extended path.</returns>
    public static string Append(string root, string relativePath)
        => $"{Path.TrimEndingDirectorySeparator(root)}\\{relativePath.Replace('/', '\\')}";
}
