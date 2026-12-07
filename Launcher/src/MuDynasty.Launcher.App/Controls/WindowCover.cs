// <copyright file="WindowCover.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

/// <summary>Finds out whether other windows hide a window.</summary>
internal static class WindowCover
{
    private const int Columns = 7;
    private const int Rows = 5;

    /// <summary>
    /// Looks at a grid of points of the window. It is covered when none of them shows a window of this process.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <returns>Whether it is covered.</returns>
    internal static bool IsCovered(nint window)
    {
        if (window == 0 || !NativeMethods.GetWindowRect(window, out var area))
        {
            return false;
        }

        for (var column = 1; column <= Columns; column++)
        {
            for (var row = 1; row <= Rows; row++)
            {
                var point = new NativePoint(
                    area.Left + ((area.Right - area.Left) * column / (Columns + 1)),
                    area.Top + ((area.Bottom - area.Top) * row / (Rows + 1)));
                var top = NativeMethods.GetAncestor(NativeMethods.WindowFromPoint(point), NativeMethods.RootAncestor);
                _ = NativeMethods.GetWindowThreadProcessId(top, out var process);
                if (process == (uint)Environment.ProcessId)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
