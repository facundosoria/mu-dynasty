// <copyright file="CacheFile.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using MuDynasty.Launcher.Core.Integrity;

/// <summary>
/// The files which the launcher writes itself. A name which another process planted as a hard link or a link
/// shares its content with a file elsewhere, so such a name is never written to: it is removed and the file is
/// created again.
/// </summary>
internal static class CacheFile
{
    private const uint GenericWrite = 0x40000000;

    private const uint ShareAll = NativeMethods.ShareRead | NativeMethods.ShareWrite | NativeMethods.ShareDelete;

    /// <summary>Removes whatever file has the name and creates a new one.</summary>
    /// <param name="root">The install root.</param>
    /// <param name="path">The file.</param>
    /// <param name="share">What others may do while it is open.</param>
    /// <param name="bufferSize">The buffer of the stream.</param>
    /// <param name="options">The options of the stream.</param>
    /// <returns>The empty file, open for writing.</returns>
    public static FileStream CreateNew(
        string root, string path, FileShare share = FileShare.Read, int bufferSize = 0, FileOptions options = FileOptions.None)
    {
        SafePath.DeleteFile(root, path);
        return new FileStream(path, FileMode.CreateNew, FileAccess.Write, share, bufferSize, options);
    }

    /// <summary>
    /// Opens a file to continue it. It is checked through the handle which is then written to. A missing or a
    /// foreign file gives a new and empty one.
    /// </summary>
    /// <param name="root">The install root.</param>
    /// <param name="path">The file.</param>
    /// <returns>The file, open for writing.</returns>
    public static FileStream OpenToContinue(string root, string path)
    {
        var fullPath = SafePath.Ensure(root, path);
        var handle = Open(fullPath, GenericWrite | NativeMethods.FileReadAttributes, NativeMethods.ShareRead);
        if (handle is not null)
        {
            var isKept = false;
            try
            {
                if (IsOwned(handle, fullPath))
                {
                    var stream = new FileStream(handle, FileAccess.Write, bufferSize: 0);
                    isKept = true;
                    return stream;
                }
            }
            finally
            {
                if (!isKept)
                {
                    handle.Dispose();
                }
            }
        }

        return CreateNew(root, fullPath);
    }

    /// <summary>Tells whether there is a file of its own, and removes a name which is a hard link or a link.</summary>
    /// <param name="root">The install root.</param>
    /// <param name="path">The file.</param>
    /// <returns>Whether the file exists and its content belongs to this name only.</returns>
    /// <exception cref="UnsafePathException">When the path leaves the root or is already seen to be a link.</exception>
    public static bool KeepOwned(string root, string path)
    {
        var fullPath = SafePath.Ensure(root, path);
        using (var handle = Open(fullPath, NativeMethods.FileReadAttributes, ShareAll))
        {
            if (handle is null)
            {
                return false;
            }

            if (IsOwned(handle, fullPath))
            {
                return true;
            }

            if (Information(handle, fullPath).Attributes.HasFlag(FileAttributes.Directory))
            {
                return false;
            }
        }

        SafePath.DeleteFile(root, fullPath);
        return false;
    }

    /// <summary>
    /// Deletes one name of a file. The attributes belong to all names, so a read-only attribute which has to be
    /// removed for the deletion is set again for the names which stay.
    /// </summary>
    /// <param name="fullPath">The checked path of an existing file.</param>
    public static void DeleteName(string fullPath)
    {
        var attributes = File.GetAttributes(fullPath);
        if (!attributes.HasFlag(FileAttributes.ReadOnly))
        {
            File.Delete(fullPath);
            return;
        }

        using var handle = Open(fullPath, NativeMethods.FileReadAttributes | NativeMethods.FileWriteAttributes, ShareAll);
        var isShared = handle is not null && Information(handle, fullPath).NumberOfLinks > 1;
        File.SetAttributes(fullPath, attributes & ~FileAttributes.ReadOnly);
        try
        {
            File.Delete(fullPath);
        }
        finally
        {
            if (isShared)
            {
                File.SetAttributes(handle!, attributes);
            }
        }
    }

    private static bool IsOwned(SafeFileHandle handle, string path)
    {
        var information = Information(handle, path);
        return information.NumberOfLinks == 1
            && (information.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Directory)) == 0;
    }

    private static unsafe NativeMethods.FileInformation Information(SafeFileHandle handle, string path)
    {
        NativeMethods.FileInformation information;
        return NativeMethods.GetFileInformationByHandle(handle, &information)
            ? information
            : throw Failure(path, Marshal.GetLastPInvokeError());
    }

    // A link at the name is opened itself, never its target. Returns null when nothing has the name.
    private static SafeFileHandle? Open(string path, uint access, uint share)
    {
        var handle = NativeMethods.CreateFile(
            ExtendedPath.From(path),
            access,
            share,
            0,
            NativeMethods.OpenExisting,
            NativeMethods.FlagBackupSemantics | NativeMethods.FlagOpenReparsePoint,
            0);
        if (!handle.IsInvalid)
        {
            return handle;
        }

        var error = Marshal.GetLastPInvokeError();
        handle.Dispose();
        return error is NativeMethods.ErrorFileNotFound or NativeMethods.ErrorPathNotFound
            ? null
            : throw Failure(path, error);
    }

    // The HRESULT keeps the Windows error, for example a full disk.
    private static IOException Failure(string path, int error)
        => new($"'{Path.GetFileName(path)}': {new Win32Exception(error).Message}", unchecked((int)0x80070000) | error);
}
