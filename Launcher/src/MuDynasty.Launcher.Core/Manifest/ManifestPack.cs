// <copyright file="ManifestPack.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>A pack: an immutable download which concatenates the objects of several files.</summary>
/// <param name="Sha256">The hash of the whole pack, which is also its name below each base URL.</param>
/// <param name="Size">The size of the pack in bytes, at most 24 MiB.</param>
public sealed record ManifestPack(Sha256Hash Sha256, long Size);
