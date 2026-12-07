// <copyright file="Junction.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Storage;

using System.Diagnostics;

/// <summary>Creates NTFS junctions, which need no special right.</summary>
internal static class Junction
{
    /// <summary>Replaces a folder, which must be empty or missing, with a junction.</summary>
    /// <param name="link">The junction.</param>
    /// <param name="target">The folder it points to.</param>
    public static void Create(string link, string target)
    {
        Directory.CreateDirectory(target);
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        if (Directory.Exists(link))
        {
            Directory.Delete(link);
        }

        var start = new ProcessStartInfo("cmd.exe")
        {
            Arguments = $"/c mklink /J \"{link}\" \"{target}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var process = Process.Start(start)!;
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            Assert.Ignore("Junctions cannot be created in the temporary folder.");
        }
    }
}
