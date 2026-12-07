// <copyright file="NativeMethods.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

/// <summary>The Windows functions of the integrity checks. Libraries are only loaded from System32.</summary>
[SuppressMessage(
    "StyleCop.CSharp.DocumentationRules",
    "SA1600:Elements should be documented",
    Justification = "The members mirror the Windows API and are documented there.")]
[SuppressMessage(
    "StyleCop.CSharp.DocumentationRules",
    "SA1601:Partial elements should be documented",
    Justification = "The generated halves of the imports need no second documentation.")]
internal static unsafe partial class NativeMethods
{
    public const int ErrorInvalidFunction = 1;
    public const int ErrorFileNotFound = 2;
    public const int ErrorPathNotFound = 3;
    public const int ErrorNotSupported = 50;
    public const int ErrorHandleEof = 38;
    public const int ErrorInvalidParameter = 87;
    public const int ErrorInvalidLevel = 124;

    public const uint Delete = 0x00010000;
    public const uint FileReadData = 0x0001;
    public const uint FileReadAttributes = 0x0080;
    public const uint FileWriteAttributes = 0x0100;
    public const uint ShareRead = 0x1;
    public const uint ShareWrite = 0x2;
    public const uint ShareDelete = 0x4;
    public const uint OpenExisting = 3;
    public const uint FlagBackupSemantics = 0x02000000;
    public const uint FlagOpenReparsePoint = 0x00200000;

    public const int CompareEqual = 2;

    public const int FileBasicInfo = 0;
    public const int FileRenameInfo = 3;
    public const int FileDispositionInfo = 4;
    public const int FileAttributeTagInfo = 9;
    public const int FileCaseSensitiveInfo = 23;
    public const uint CaseSensitiveDirectoryFlag = 0x1;

    public const uint WinTrustUiNone = 2;
    public const uint WinTrustRevokeWholeChain = 1;
    public const uint WinTrustChoiceFile = 1;
    public const uint WinTrustStateVerify = 1;
    public const uint WinTrustStateClose = 2;
    public const uint WinTrustRevocationCheckChain = 0x00000040;
    public const uint WinTrustCacheOnlyUrlRetrieval = 0x00001000;
    public const uint WinTrustDisableMd2Md4 = 0x00002000;

    private const string Kernel32 = "kernel32.dll";
    private const string WinTrust = "wintrust.dll";
    private const int StreamNameLength = 296;

    [LibraryImport(Kernel32, EntryPoint = "FindFirstStreamW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial SafeFindStreamHandle FindFirstStream(string fileName, int infoLevel, FindStreamData* data, uint flags);

    [LibraryImport(Kernel32, EntryPoint = "FindNextStreamW", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool FindNextStream(SafeFindStreamHandle handle, FindStreamData* data);

    [LibraryImport(Kernel32, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool FindClose(nint handle);

    [LibraryImport(Kernel32, EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial SafeFileHandle CreateFile(
        string fileName, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [LibraryImport(Kernel32, EntryPoint = "GetFinalPathNameByHandleW", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial uint GetFinalPathNameByHandle(SafeFileHandle handle, char* path, uint length, uint flags);

    [LibraryImport(Kernel32, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetFileInformationByHandleEx(SafeFileHandle handle, int infoClass, void* info, uint size);

    [LibraryImport(Kernel32, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetFileInformationByHandle(SafeFileHandle handle, FileInformation* information);

    [LibraryImport(Kernel32, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetFileInformationByHandle(SafeFileHandle handle, int infoClass, void* info, uint size);

    [LibraryImport(Kernel32, SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial int CompareStringOrdinal(
        string first, int firstLength, string second, int secondLength, [MarshalAs(UnmanagedType.Bool)] bool ignoreCase);

    [LibraryImport(WinTrust)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial int WinVerifyTrust(nint window, Guid* action, WinTrustData* data);

    [LibraryImport(WinTrust)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial nint WTHelperProvDataFromStateData(nint stateData);

    [LibraryImport(WinTrust)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial CryptProviderSigner* WTHelperGetProvSignerFromChain(
        nint providerData, uint signerIndex, int counterSigner, uint counterSignerIndex);

    [LibraryImport(WinTrust)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static partial CryptProviderCertificate* WTHelperGetProvCertFromChain(CryptProviderSigner* signer, uint certificateIndex);

    /// <summary>WIN32_FIND_STREAM_DATA.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct FindStreamData
    {
        public long StreamSize;
        public fixed char StreamName[StreamNameLength];
    }

    /// <summary>FILE_ATTRIBUTE_TAG_INFO.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct AttributeTagInfo
    {
        public uint FileAttributes;
        public uint ReparseTag;
    }

    /// <summary>BY_HANDLE_FILE_INFORMATION; the times and the sizes are split into two halves.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct FileInformation
    {
        public FileAttributes Attributes;
        public uint CreationTimeLow;
        public uint CreationTimeHigh;
        public uint LastAccessTimeLow;
        public uint LastAccessTimeHigh;
        public uint LastWriteTimeLow;
        public uint LastWriteTimeHigh;
        public uint VolumeSerialNumber;
        public uint FileSizeHigh;
        public uint FileSizeLow;
        public uint NumberOfLinks;
        public uint FileIndexHigh;
        public uint FileIndexLow;
    }

    /// <summary>FILE_BASIC_INFO; a time of zero leaves the time as it is.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct BasicInfo
    {
        public long CreationTime;
        public long LastAccessTime;
        public long LastWriteTime;
        public long ChangeTime;
        public uint FileAttributes;
    }

    /// <summary>WINTRUST_FILE_INFO.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct WinTrustFileInfo
    {
        public uint Size;
        public nint FilePath;
        public nint File;
        public nint KnownSubject;
    }

    /// <summary>WINTRUST_DATA.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct WinTrustData
    {
        public uint Size;
        public nint PolicyCallbackData;
        public nint SipClientData;
        public uint UiChoice;
        public uint RevocationChecks;
        public uint UnionChoice;
        public WinTrustFileInfo* File;
        public uint StateAction;
        public nint StateData;
        public nint UrlReference;
        public uint ProviderFlags;
        public uint UiContext;
        public nint SignatureSettings;
    }

    /// <summary>The first members of CRYPT_PROVIDER_SGNR.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CryptProviderSigner
    {
        public uint Size;
        public uint VerifyAsOfLow;
        public uint VerifyAsOfHigh;
        public uint CertificateCount;
    }

    /// <summary>The first members of CRYPT_PROVIDER_CERT.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CryptProviderCertificate
    {
        public uint Size;
        public nint Context;
    }
}
