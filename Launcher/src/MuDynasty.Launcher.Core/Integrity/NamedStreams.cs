// <copyright file="NamedStreams.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

using System.ComponentModel;
using System.Runtime.InteropServices;

/// <summary>Lists the NTFS alternate data streams of a file or folder.</summary>
internal static class NamedStreams
{
    private const int StandardInfoLevel = 0;

    /// <summary>Lists the streams other than the unnamed data stream.</summary>
    /// <param name="extendedPath">The extended path of the file or folder.</param>
    /// <returns>The stream names; empty if there are none or the volume has no streams.</returns>
    /// <exception cref="IOException">When the streams cannot be read.</exception>
    public static unsafe IReadOnlyList<string> List(string extendedPath)
    {
        var names = new List<string>();
        NativeMethods.FindStreamData data;
        using var search = NativeMethods.FindFirstStream(extendedPath, StandardInfoLevel, &data, 0);
        if (search.IsInvalid)
        {
            var error = Marshal.GetLastPInvokeError();

            // A folder without streams, a volume without stream support, or an entry which is gone by now.
            return MeansNoStreams(error) ? names : throw Failure(extendedPath, error);
        }

        do
        {
            // The form is ":name:$DATA"; the unnamed stream is "::$DATA".
            var text = new string(data.StreamName);
            var end = text.LastIndexOf(':');
            if (end > 1)
            {
                names.Add(text[1..end]);
            }
        }
        while (NativeMethods.FindNextStream(search, &data));

        var last = Marshal.GetLastPInvokeError();
        return last == NativeMethods.ErrorHandleEof ? names : throw Failure(extendedPath, last);
    }

    private static bool MeansNoStreams(int error)
        => error is NativeMethods.ErrorHandleEof
            or NativeMethods.ErrorInvalidParameter
            or NativeMethods.ErrorInvalidFunction
            or NativeMethods.ErrorNotSupported
            or NativeMethods.ErrorFileNotFound
            or NativeMethods.ErrorPathNotFound;

    private static IOException Failure(string path, int error)
        => new($"The streams of '{Path.GetFileName(path)}' cannot be read: {new Win32Exception(error).Message}");
}
