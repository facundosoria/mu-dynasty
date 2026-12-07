// <copyright file="TestLinks.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Integrity;

using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.TestKit;

/// <summary>Creates the links of the file system tests, or ignores a test which cannot have them.</summary>
internal static class TestLinks
{
    private const string OutsideContent = "MZ outside";

    /// <summary>Ignores the test unless the folder of an installation is on NTFS.</summary>
    /// <param name="install">The installation.</param>
    public static void RequireNtfs(TempInstall install)
    {
        var format = new DriveInfo(Path.GetPathRoot(install.Root)!).DriveFormat;
        if (format != "NTFS")
        {
            Assert.Ignore($"The temporary folder is on {format}; alternate data streams and junctions need NTFS.");
        }
    }

    /// <summary>Creates a junction, which needs no special permission.</summary>
    /// <param name="link">The path of the junction.</param>
    /// <param name="target">The existing target folder.</param>
    public static void CreateJunction(string link, string target)
    {
        var (exitCode, output) = Run("cmd.exe", "/c", "mklink", "/J", link, target);
        if (exitCode != 0)
        {
            Assert.Ignore($"The junction cannot be created: {output}");
        }
    }

    /// <summary>Marks an empty folder as case-sensitive, or ignores the test if Windows refuses it.</summary>
    /// <param name="folder">The folder. Folders created inside of it afterwards are marked too.</param>
    public static void MakeCaseSensitive(string folder)
    {
        using var handle = NativeMethods.CreateFile(
            folder,
            NativeMethods.FileWriteAttributes,
            NativeMethods.ShareRead | NativeMethods.ShareWrite | NativeMethods.ShareDelete,
            0,
            NativeMethods.OpenExisting,
            NativeMethods.FlagBackupSemantics,
            0);
        Assert.That(handle.IsInvalid, Is.False, "The folder cannot be opened.");
        var flags = NativeMethods.CaseSensitiveDirectoryFlag;
        if (!SetFileInformationByHandle(handle, NativeMethods.FileCaseSensitiveInfo, ref flags, sizeof(uint)))
        {
            var reason = new Win32Exception(Marshal.GetLastWin32Error()).Message;
            Assert.Ignore($"The folder cannot be made case-sensitive (needs the Windows feature and the right to use it): {reason}");
        }
    }

    /// <summary>Creates a symbolic link to a file, or ignores the test without the permission for it.</summary>
    /// <param name="link">The path of the link.</param>
    /// <param name="target">The target file.</param>
    public static void CreateFileSymbolicLink(string link, string target)
    {
        try
        {
            File.CreateSymbolicLink(link, target);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Assert.Ignore($"This user may not create symbolic links (needs developer mode or elevation): {exception.Message}");
        }
    }

    /// <summary>Creates a folder outside of the installation with one file, keep.dll.</summary>
    /// <param name="install">The installation.</param>
    /// <returns>The folder.</returns>
    public static string CreateOutsideFolder(TempInstall install)
    {
        var outside = Path.Combine(install.Root, "outside");
        Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside, "keep.dll"), OutsideContent);
        return outside;
    }

    /// <summary>Asserts that the folder of <see cref="CreateOutsideFolder"/> was not touched.</summary>
    /// <param name="outside">The folder.</param>
    public static void AssertUntouched(string outside)
    {
        Assert.That(Directory.GetFileSystemEntries(outside).Select(Path.GetFileName), Is.EqualTo(new[] { "keep.dll" }));
        Assert.That(File.ReadAllText(Path.Combine(outside, "keep.dll")), Is.EqualTo(OutsideContent));
    }

    // Declared here because only tests set the mark.
    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFileInformationByHandle(SafeFileHandle handle, int infoClass, ref uint info, int size);

    private static (int ExitCode, string Output) Run(string systemProgram, params string[] arguments)
    {
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, systemProgram))
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        var output = new StringBuilder();
        using var process = new Process { StartInfo = start };
        process.OutputDataReceived += (_, line) => Append(output, line.Data);
        process.ErrorDataReceived += (_, line) => Append(output, line.Data);
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();
        return (process.ExitCode, output.ToString());
    }

    private static void Append(StringBuilder output, string? line)
    {
        lock (output)
        {
            output.AppendLine(line);
        }
    }
}
