// <copyright file="ExtraFileReason.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

/// <summary>Why an extra file got its action.</summary>
public enum ExtraFileReason
{
    /// <summary>It is allowed.</summary>
    Allowed,

    /// <summary>It matches integrity.blockedExtraPatterns (dll, exe, asi, scripts…).</summary>
    BlockedPattern,

    /// <summary>Any extra file starting with "MZ", whatever its name.</summary>
    PortableExecutable,

    /// <summary>A "*.local" folder or file, e.g. Main.exe.local.</summary>
    DllRedirection,

    /// <summary>A named stream on a manifest file or folder.</summary>
    AlternateDataStream,

    /// <summary>A symlink, junction or other reparse point inside the game folder.</summary>
    ReparsePoint,

    /// <summary>A folder inside the game folder marked case sensitive; the launcher cannot isolate it and the player removes the mark.</summary>
    CaseSensitiveDirectory,

    /// <summary>It matches integrity.quarantineExtraPatterns.</summary>
    UnlistedData,

    /// <summary>None of the rules apply.</summary>
    Unknown,
}
