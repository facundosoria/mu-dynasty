// <copyright file="GameProcessDetector.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Launch;

using System.ComponentModel;
using System.Diagnostics;

/// <summary>Finds the processes whose main module lies in the game folder.</summary>
internal sealed class GameProcessDetector : IGameProcessDetector
{
    /// <inheritdoc />
    public IReadOnlyList<int> FindRunning(string gameDirectory)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameDirectory);
        var folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(gameDirectory)) + Path.DirectorySeparatorChar;
        var found = new List<int>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (MainModuleOf(process)?.StartsWith(folder, StringComparison.OrdinalIgnoreCase) == true)
                {
                    found.Add(process.Id);
                }
            }
        }

        return found;
    }

    private static string? MainModuleOf(Process process)
    {
        try
        {
            return process.MainModule?.FileName;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            // System processes, processes of other users and processes which just exited cannot be inspected.
            return null;
        }
    }
}
