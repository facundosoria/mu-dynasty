// <copyright file="ManifestObject.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>Where the stored bytes of a file are: a range of a pack.</summary>
/// <param name="Pack">The hash of the pack which contains the object.</param>
/// <param name="Offset">The position of the object inside the pack.</param>
/// <param name="PackedSize">The size of the stored bytes.</param>
/// <param name="PackedSha256">The hash of the stored bytes.</param>
/// <param name="Encoding">How the stored bytes encode the file.</param>
public sealed record ManifestObject(Sha256Hash Pack, long Offset, long PackedSize, Sha256Hash PackedSha256, ObjectEncoding Encoding);
