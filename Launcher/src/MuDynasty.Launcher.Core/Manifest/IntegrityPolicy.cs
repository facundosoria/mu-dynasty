// <copyright file="IntegrityPolicy.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>The signed rules about extra files and processes.</summary>
/// <param name="AllowedExtraFiles">Extra files which are ignored.</param>
/// <param name="BlockedExtraPatterns">Extra files which block playing.</param>
/// <param name="QuarantineExtraPatterns">Extra files which are moved to quarantine.</param>
/// <param name="ProcessBlocklist">Processes which block playing.</param>
/// <param name="FullCheckIntervalDays">How often a full scan is due.</param>
public sealed record IntegrityPolicy(
    IReadOnlyList<PathGlob> AllowedExtraFiles,
    IReadOnlyList<PathGlob> BlockedExtraPatterns,
    IReadOnlyList<PathGlob> QuarantineExtraPatterns,
    IReadOnlyList<ProcessRule> ProcessBlocklist,
    int FullCheckIntervalDays);
