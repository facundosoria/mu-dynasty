// <copyright file="LauncherUpdateCandidate.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.SelfUpdate;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>An update which the update feed offers.</summary>
/// <param name="Version">The offered version.</param>
/// <param name="FullPackageSha256">The hash of its full package.</param>
public sealed record LauncherUpdateCandidate(string Version, Sha256Hash FullPackageSha256);
