// <copyright file="FileKind.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>How a file is treated by the quick scan and before launching.</summary>
public enum FileKind
{
    /// <summary>Checked by size and timestamp in a quick scan; hashed in a full scan.</summary>
    Data,

    /// <summary>Data which grants an advantage when edited; hashed on every quick scan.</summary>
    Critical,

    /// <summary>Code (exe, dll); hashed on every quick scan and again right before launching.</summary>
    Executable,
}
