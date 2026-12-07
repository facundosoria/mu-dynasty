// <copyright file="Shell.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Views;

using System.ComponentModel;
using System.Diagnostics;
using System.IO;

/// <summary>Opens things of Windows for the player.</summary>
internal static class Shell
{
    /// <summary>Opens a web page in the browser. Only secure addresses are opened.</summary>
    /// <param name="address">The address; <see langword="null"/> does nothing.</param>
    internal static void OpenPage(Uri? address)
    {
        if (address is { IsAbsoluteUri: true } && address.Scheme == Uri.UriSchemeHttps)
        {
            _ = Open(address.AbsoluteUri);
        }
    }

    /// <summary>Opens a folder in the file explorer, creating it if needed.</summary>
    /// <param name="folder">The full path.</param>
    /// <returns>Whether it opened.</returns>
    internal static bool OpenFolder(string folder)
    {
        if (!Path.IsPathFullyQualified(folder))
        {
            return false;
        }

        try
        {
            Directory.CreateDirectory(folder);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        // A trailing separator makes sure that Windows opens a folder and never runs a file of that name.
        return Open(Path.TrimEndingDirectorySeparator(folder) + Path.DirectorySeparatorChar);
    }

    private static bool Open(string target)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            return true;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }
}
