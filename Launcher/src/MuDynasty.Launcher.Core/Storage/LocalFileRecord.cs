// <copyright file="LocalFileRecord.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>What is known about an installed file.</summary>
/// <param name="Size">The size.</param>
/// <param name="LastWriteTimeUtc">The last write time.</param>
/// <param name="Sha256">The hash at that time.</param>
public sealed record LocalFileRecord(long Size, DateTime LastWriteTimeUtc, Sha256Hash Sha256);
