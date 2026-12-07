// <copyright file="CodeExtensions.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>
/// The extensions of files which Windows runs, installs or hands to an interpreter. They decide which
/// <see cref="FileKind"/> a file of a manifest may have, both when it is published and when it is read.
/// </summary>
/// <remarks>Only the end of the path counts, without case: "setup.exe.bmd" is no code.</remarks>
public static class CodeExtensions
{
    // These must be executable.
    private static readonly string[] Programs =
    [
        ".exe", ".dll", ".sys", ".asi", ".ocx", ".cpl", ".scr", ".com", ".pif",
        ".bat", ".cmd", ".ps1", ".psm1", ".msi", ".msp", ".msc", ".jar",
        ".lnk", ".url", ".scf", ".appref-ms", ".application", ".reg", ".inf", ".chm",
    ];

    // The web interface of the client ships scripts which are no programs: they may also be critical.
    private static readonly string[] Scripts = [".js", ".jse", ".vbs", ".vbe", ".wsf", ".wsh", ".hta"];

    /// <summary>Checks whether a file must not have the kind <see cref="FileKind.Data"/>.</summary>
    /// <param name="path">The path or name of the file.</param>
    /// <returns>
    /// <see langword="true"/> for programs and scripts. Such a file must be <see cref="FileKind.Executable"/>, unless
    /// <see cref="IsScriptAllowedAsCritical"/> also allows <see cref="FileKind.Critical"/>.
    /// </returns>
    public static bool IsForbiddenAsData(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return EndsWithAny(path, Programs) || EndsWithAny(path, Scripts);
    }

    /// <summary>Checks whether a file is a script, for which <see cref="FileKind.Critical"/> is enough.</summary>
    /// <param name="path">The path or name of the file.</param>
    /// <returns><see langword="true"/> for scripts; they are also forbidden as data.</returns>
    public static bool IsScriptAllowedAsCritical(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return EndsWithAny(path, Scripts);
    }

    private static bool EndsWithAny(string path, string[] extensions)
        => extensions.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
}
