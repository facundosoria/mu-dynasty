// <copyright file="ScanMode.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Scanning;

/// <summary>How thorough a scan is.</summary>
public enum ScanMode
{
    /// <summary>Hashes code and critical files; trusts size and timestamp for the rest.</summary>
    Quick,

    /// <summary>Hashes everything.</summary>
    Full,
}
