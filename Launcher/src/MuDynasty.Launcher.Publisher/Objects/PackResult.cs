// <copyright file="PackResult.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Objects;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>The packs of a publication.</summary>
/// <param name="Files">The files, in the order of the input.</param>
/// <param name="Packs">The packs which the files use.</param>
/// <param name="NewPacks">The packs which were not in the store.</param>
/// <param name="UploadedBytes">The size of the new packs.</param>
/// <param name="ReusedFiles">The files which were not compressed again.</param>
/// <param name="Compacted">Whether everything was packed again because the live packs were too empty.</param>
internal sealed record PackResult(
    IReadOnlyList<PackedFile> Files,
    IReadOnlyList<ManifestPack> Packs,
    IReadOnlyList<ManifestPack> NewPacks,
    long UploadedBytes,
    int ReusedFiles,
    bool Compacted);
