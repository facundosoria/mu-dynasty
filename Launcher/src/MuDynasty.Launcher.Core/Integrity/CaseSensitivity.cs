// <copyright file="CaseSensitivity.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

using System.ComponentModel;
using System.Runtime.InteropServices;

/// <summary>
/// Finds what lets two files differ only in the case of their names: the per-folder case sensitivity of NTFS,
/// and entries which already do. Windows and the game compare names without case, so either one hides which
/// file is really used.
/// </summary>
internal static class CaseSensitivity
{
    /// <summary>Reads whether a folder is marked as case-sensitive.</summary>
    /// <param name="extendedPath">The extended path of a folder which is not a link.</param>
    /// <returns>
    /// Whether the mark is set; <see langword="false"/> too if Windows or the volume has no such mark, or the
    /// folder is gone.
    /// </returns>
    /// <exception cref="IOException">When the folder cannot be asked.</exception>
    public static unsafe bool IsMarked(string extendedPath)
    {
        using var folder = NativeMethods.CreateFile(
            extendedPath,
            NativeMethods.FileReadAttributes,
            NativeMethods.ShareRead | NativeMethods.ShareWrite | NativeMethods.ShareDelete,
            0,
            NativeMethods.OpenExisting,
            NativeMethods.FlagBackupSemantics | NativeMethods.FlagOpenReparsePoint,
            0);
        if (folder.IsInvalid)
        {
            var openError = Marshal.GetLastPInvokeError();
            return openError is NativeMethods.ErrorFileNotFound or NativeMethods.ErrorPathNotFound
                ? false
                : throw Failure(extendedPath, openError);
        }

        uint flags;
        if (NativeMethods.GetFileInformationByHandleEx(folder, NativeMethods.FileCaseSensitiveInfo, &flags, sizeof(uint)))
        {
            return (flags & NativeMethods.CaseSensitiveDirectoryFlag) != 0;
        }

        var error = Marshal.GetLastPInvokeError();
        return MeansNoSupport(error) ? false : throw Failure(extendedPath, error);
    }

    /// <summary>Finds the entries of one folder whose names differ only in case.</summary>
    /// <param name="relativePaths">Paths with '/' separators, as they are on disk.</param>
    /// <returns>Every path which has such a twin, compared exactly.</returns>
    /// <remarks>
    /// The case table of Windows decides, as it does for the file system. The one of .NET is not the same: it
    /// also takes the long s for an "S", although both names can lie in an ordinary folder.
    /// </remarks>
    public static IReadOnlySet<string> FindTwins(IEnumerable<string> relativePaths)
    {
        var sorted = relativePaths.Distinct(StringComparer.Ordinal).ToList();
        sorted.Sort(CompareEntries);

        // Twins are neighbours in this order.
        var twins = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 1; index < sorted.Count; index++)
        {
            if (CompareEntries(sorted[index - 1], sorted[index]) == 0)
            {
                twins.Add(sorted[index - 1]);
                twins.Add(sorted[index]);
            }
        }

        return twins;
    }

    // The folder is compared exactly: "data/x" and "Data/X" are in two folders, which are twins themselves.
    private static int CompareEntries(string first, string second)
    {
        var firstName = first.LastIndexOf('/') + 1;
        var secondName = second.LastIndexOf('/') + 1;
        var folders = first.AsSpan(0, firstName).SequenceCompareTo(second.AsSpan(0, secondName));
        return folders != 0 ? folders : CompareNames(first[firstName..], second[secondName..]);
    }

    private static int CompareNames(string first, string second)
    {
        var result = NativeMethods.CompareStringOrdinal(first, first.Length, second, second.Length, ignoreCase: true);
        return result != 0
            ? result - NativeMethods.CompareEqual
            : throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    // What Windows answers if it, or the file system of the volume, does not know the question.
    private static bool MeansNoSupport(int error)
        => error is NativeMethods.ErrorInvalidFunction
            or NativeMethods.ErrorNotSupported
            or NativeMethods.ErrorInvalidParameter
            or NativeMethods.ErrorInvalidLevel;

    private static IOException Failure(string path, int error)
        => new($"The case sensitivity of '{Path.GetFileName(path)}' cannot be read: {new Win32Exception(error).Message}");
}
