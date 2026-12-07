// <copyright file="FullPackageInfo.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>The archive with the whole client, for a manual installation.</summary>
/// <param name="Url">Where it is downloaded.</param>
/// <param name="Size">Its size in bytes.</param>
/// <param name="Sha256">Its hash.</param>
public sealed record FullPackageInfo(Uri Url, long Size, Sha256Hash Sha256);
