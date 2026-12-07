// <copyright file="LauncherReleaseInfo.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>The current release of the launcher.</summary>
/// <param name="Version">The launcher version.</param>
/// <param name="Feed">The update feed.</param>
/// <param name="PackageSha256">The hash of the full update package.</param>
public sealed record LauncherReleaseInfo(string Version, Uri Feed, Sha256Hash PackageSha256);
