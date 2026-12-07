// <copyright file="NativeMethods.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Composition;

using System.Runtime.InteropServices;

/// <summary>The functions of Windows which the start of the application needs.</summary>
internal static partial class NativeMethods
{
    /// <summary>The folders which are searched: <c>LOAD_LIBRARY_SEARCH_SYSTEM32</c> and no other.</summary>
    internal const uint LibrarySearchFlags = 0x00000800;

    /// <summary>
    /// Limits the search for libraries which are loaded by name to System32, so that a library of Windows planted
    /// next to the application or in another folder, such as the current one, is not loaded. The own libraries of
    /// the application and of .NET are loaded by their full path, which this does not affect.
    /// </summary>
    /// <returns>Whether Windows accepted it.</returns>
    public static bool RestrictLibrarySearch() => SetDefaultDllDirectories(LibrarySearchFlags);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetDefaultDllDirectories(uint directoryFlags);
}
