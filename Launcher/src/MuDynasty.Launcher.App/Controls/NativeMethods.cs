// <copyright file="NativeMethods.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Runtime.InteropServices;

/// <summary>The Windows functions which tell whether a window can be seen.</summary>
internal static partial class NativeMethods
{
    /// <summary>The flag of <see cref="GetAncestor"/> which returns the top level window.</summary>
    internal const uint RootAncestor = 2;

    /// <summary>Gets the position of a window in screen pixels.</summary>
    /// <param name="window">The window.</param>
    /// <param name="rectangle">The position.</param>
    /// <returns>Whether it succeeded.</returns>
    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetWindowRect(nint window, out NativeRectangle rectangle);

    /// <summary>Gets the window which is visible at a point.</summary>
    /// <param name="point">The point in screen pixels.</param>
    /// <returns>The window.</returns>
    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint WindowFromPoint(NativePoint point);

    /// <summary>Gets an ancestor of a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="flags">Which ancestor.</param>
    /// <returns>The ancestor.</returns>
    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GetAncestor(nint window, uint flags);

    /// <summary>Gets the process of a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="processId">The process.</param>
    /// <returns>The thread.</returns>
    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint GetWindowThreadProcessId(nint window, out uint processId);
}
