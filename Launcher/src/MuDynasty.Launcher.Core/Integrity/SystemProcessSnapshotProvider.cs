// <copyright file="SystemProcessSnapshotProvider.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

using System.ComponentModel;
using System.Diagnostics;

/// <summary>Lists the processes of this computer. The list stays on the computer.</summary>
internal sealed class SystemProcessSnapshotProvider : IProcessSnapshotProvider
{
    private const string ImageExtension = ".exe";

    /// <inheritdoc />
    public IReadOnlyList<RunningProcessInfo> Capture()
    {
        var processes = new List<RunningProcessInfo>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (Describe(process) is { } info)
                {
                    processes.Add(info);
                }
            }
        }

        return processes;
    }

    /// <summary>Reads one process.</summary>
    /// <param name="process">The process.</param>
    /// <returns>Its description, or <see langword="null"/> if it ended or denies access to its name.</returns>
    internal static RunningProcessInfo? Describe(Process process)
    {
        int id;
        string name;
        try
        {
            id = process.Id;
            name = process.ProcessName;
        }
        catch (Exception exception) when (IsUnreadable(exception))
        {
            return null;
        }

        string? title = null;
        try
        {
            title = process.MainWindowTitle;
        }
        catch (Exception exception) when (IsUnreadable(exception))
        {
            // The name is enough for the image rules.
        }

        return new RunningProcessInfo(id, name + ImageExtension, string.IsNullOrEmpty(title) ? null : title);
    }

    // What Process throws for a process which has exited or which may not be inspected.
    private static bool IsUnreadable(Exception exception)
        => exception is InvalidOperationException or Win32Exception or NotSupportedException;
}
