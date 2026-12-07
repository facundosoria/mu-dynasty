// <copyright file="PinnedHandle.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

using System.Buffers.Binary;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

/// <summary>
/// An open file, folder or link which is checked and changed through its handle. The handle never follows a
/// link at the path, its final path is compared with the expected one, and while it is open neither the entry
/// nor a folder above it can be exchanged. So what is changed is what was checked.
/// </summary>
internal sealed class PinnedHandle : IDisposable
{
    // Access which lists, reads, moves and deletes an entry.
    private const uint ChangeAccess = NativeMethods.Delete | NativeMethods.FileReadData
        | NativeMethods.FileReadAttributes | NativeMethods.FileWriteAttributes;

    // Access which only keeps an entry in its place.
    private const uint PinAccess = NativeMethods.FileReadData | NativeMethods.FileReadAttributes;

    // Access which keeps a file in its place and may set its attributes again.
    private const uint AttributeAccess = PinAccess | NativeMethods.FileWriteAttributes;

    private const uint LinkFlags = NativeMethods.FlagBackupSemantics | NativeMethods.FlagOpenReparsePoint;

    private readonly SafeFileHandle _handle;

    private PinnedHandle(SafeFileHandle handle, string path)
    {
        this._handle = handle;
        this.Path = path;
    }

    /// <summary>Gets the extended path which was opened.</summary>
    public string Path { get; }

    /// <summary>Gets the attributes of the opened entry.</summary>
    public unsafe FileAttributes Attributes
    {
        get
        {
            NativeMethods.AttributeTagInfo info;
            var isRead = NativeMethods.GetFileInformationByHandleEx(
                this._handle, NativeMethods.FileAttributeTagInfo, &info, (uint)sizeof(NativeMethods.AttributeTagInfo));
            return isRead ? (FileAttributes)info.FileAttributes : throw Failure(this.Path, Marshal.GetLastPInvokeError());
        }
    }

    /// <summary>Gets the final path of the install root, following the links which lead to it.</summary>
    /// <param name="root">The extended path of the root folder.</param>
    /// <returns>The final path.</returns>
    public static string ResolveDirectory(string root)
    {
        using var handle = Create(root, NativeMethods.FileReadAttributes, NativeMethods.FlagBackupSemantics);
        return FinalPath(handle, root);
    }

    /// <summary>Opens an entry which must stay where it is.</summary>
    /// <param name="path">The extended path.</param>
    /// <param name="expectedFinalPath">Where the entry must really be.</param>
    /// <returns>The handle.</returns>
    public static PinnedHandle Pin(string path, string expectedFinalPath) => Open(path, expectedFinalPath, PinAccess);

    /// <summary>Opens a folder which must stay where it is. A link or a file is refused.</summary>
    /// <param name="path">The extended path.</param>
    /// <param name="expectedFinalPath">Where the folder must really be.</param>
    /// <returns>The handle.</returns>
    /// <exception cref="IOException">When the path is not a real folder at the expected place.</exception>
    public static PinnedHandle PinDirectory(string path, string expectedFinalPath)
    {
        // The final path of a link which is opened itself is its own path, so the attributes are checked too.
        var pinned = Pin(path, expectedFinalPath);
        try
        {
            var attributes = pinned.Attributes;
            return attributes.HasFlag(FileAttributes.Directory) && !attributes.HasFlag(FileAttributes.ReparsePoint)
                ? pinned
                : throw new IOException($"'{System.IO.Path.GetFileName(path)}' is not a folder of its own; it is not used.");
        }
        catch
        {
            pinned.Dispose();
            throw;
        }
    }

    /// <summary>Opens an entry which must stay where it is and whose attributes may be set.</summary>
    /// <param name="path">The extended path.</param>
    /// <param name="expectedFinalPath">Where the entry must really be.</param>
    /// <returns>The handle.</returns>
    public static PinnedHandle PinForAttributes(string path, string expectedFinalPath)
        => Open(path, expectedFinalPath, AttributeAccess);

    /// <summary>Opens an entry to move or delete it.</summary>
    /// <param name="path">The extended path.</param>
    /// <param name="expectedFinalPath">Where the entry must really be.</param>
    /// <returns>The handle.</returns>
    public static PinnedHandle OpenForChange(string path, string expectedFinalPath) => Open(path, expectedFinalPath, ChangeAccess);

    /// <summary>Opens a named stream of a pinned file to read and delete it.</summary>
    /// <param name="streamPath">The extended path with the stream name.</param>
    /// <returns>The handle.</returns>
    public static PinnedHandle OpenStream(string streamPath)
        => new(Create(streamPath, ChangeAccess, LinkFlags), streamPath);

    /// <summary>Copies the content into a new file.</summary>
    /// <param name="destination">The path of the new file.</param>
    /// <returns>The number of bytes.</returns>
    public long CopyTo(string destination)
    {
        // The stream gets its own reference, so this handle stays open for the deletion.
        var added = false;
        this._handle.DangerousAddRef(ref added);
        try
        {
            using var borrowed = new SafeFileHandle(this._handle.DangerousGetHandle(), ownsHandle: false);
            using var source = new FileStream(borrowed, FileAccess.Read);
            using var target = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            source.CopyTo(target);
            return target.Length;
        }
        finally
        {
            if (added)
            {
                this._handle.DangerousRelease();
            }
        }
    }

    /// <summary>Moves the opened entry on the same volume. An existing destination is an error.</summary>
    /// <param name="destination">The extended destination path.</param>
    public unsafe void MoveTo(string destination)
    {
        // FILE_RENAME_INFO: flags, root directory handle, name length in bytes, name.
        var rootOffset = nint.Size;
        var lengthOffset = rootOffset + nint.Size;
        var nameOffset = lengthOffset + sizeof(uint);
        var nameBytes = destination.Length * sizeof(char);
        var buffer = new byte[nameOffset + nameBytes + sizeof(char)];
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(lengthOffset), (uint)nameBytes);
        MemoryMarshal.AsBytes(destination.AsSpan()).CopyTo(buffer.AsSpan(nameOffset));
        fixed (byte* info = buffer)
        {
            if (!NativeMethods.SetFileInformationByHandle(this._handle, NativeMethods.FileRenameInfo, info, (uint)buffer.Length))
            {
                throw Failure(this.Path, Marshal.GetLastPInvokeError());
            }
        }
    }

    /// <summary>Removes the read-only attribute, which would prevent a deletion.</summary>
    public void ClearReadOnly()
    {
        var attributes = this.Attributes;
        if (!attributes.HasFlag(FileAttributes.ReadOnly))
        {
            return;
        }

        this.SetAttributes(attributes & ~FileAttributes.ReadOnly);
    }

    /// <summary>Sets the attributes of the opened entry.</summary>
    /// <param name="attributes">The attributes.</param>
    public unsafe void SetAttributes(FileAttributes attributes)
    {
        var info = new NativeMethods.BasicInfo
        {
            // Zero means "unchanged", so a file without other attributes becomes a normal one.
            FileAttributes = (uint)(attributes == 0 ? FileAttributes.Normal : attributes),
        };
        if (!NativeMethods.SetFileInformationByHandle(
            this._handle, NativeMethods.FileBasicInfo, &info, (uint)sizeof(NativeMethods.BasicInfo)))
        {
            throw Failure(this.Path, Marshal.GetLastPInvokeError());
        }
    }

    /// <summary>Deletes the opened entry when the handle is closed. A link is deleted, never its target.</summary>
    public unsafe void DeleteOnClose()
    {
        byte delete = 1;
        if (!NativeMethods.SetFileInformationByHandle(this._handle, NativeMethods.FileDispositionInfo, &delete, sizeof(byte)))
        {
            throw Failure(this.Path, Marshal.GetLastPInvokeError());
        }
    }

    /// <inheritdoc />
    public void Dispose() => this._handle.Dispose();

    private static PinnedHandle Open(string path, string expectedFinalPath, uint access)
    {
        var handle = Create(path, access, LinkFlags);
        try
        {
            return string.Equals(FinalPath(handle, path), expectedFinalPath, StringComparison.OrdinalIgnoreCase)
                ? new PinnedHandle(handle, path)
                : throw new IOException($"'{System.IO.Path.GetFileName(path)}' is reached through a link; it is not touched.");
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    // Sharing without "delete" is what keeps the entry in its place.
    private static SafeFileHandle Create(string path, uint access, uint flags)
    {
        var handle = NativeMethods.CreateFile(
            path, access, NativeMethods.ShareRead | NativeMethods.ShareWrite, 0, NativeMethods.OpenExisting, flags, 0);
        if (!handle.IsInvalid)
        {
            return handle;
        }

        var error = Marshal.GetLastPInvokeError();
        handle.Dispose();
        throw Failure(path, error);
    }

    private static unsafe string FinalPath(SafeFileHandle handle, string path)
    {
        var buffer = new char[short.MaxValue];
        fixed (char* start = buffer)
        {
            var length = NativeMethods.GetFinalPathNameByHandle(handle, start, (uint)buffer.Length, 0);
            return length > 0 && length < buffer.Length
                ? new string(start, 0, (int)length)
                : throw Failure(path, Marshal.GetLastPInvokeError());
        }
    }

    private static IOException Failure(string path, int error)
    {
        var message = $"'{System.IO.Path.GetFileName(path)}': {new Win32Exception(error).Message}";
        return error switch
        {
            NativeMethods.ErrorFileNotFound => new FileNotFoundException(message),
            NativeMethods.ErrorPathNotFound => new DirectoryNotFoundException(message),
            _ => new IOException(message),
        };
    }
}
