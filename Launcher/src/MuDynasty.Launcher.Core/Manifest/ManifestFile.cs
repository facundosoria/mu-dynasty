// <copyright file="ManifestFile.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

using System.Diagnostics.CodeAnalysis;

/// <summary>One file of the game folder.</summary>
/// <param name="Path">The path inside the game folder.</param>
/// <param name="Size">The size of the file.</param>
/// <param name="Sha256">The hash of the file.</param>
/// <param name="Object">Where the file is downloaded from.</param>
/// <param name="Kind">How the file is checked.</param>
[SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "'Object' is the name of the manifest property.")]
public sealed record ManifestFile(ManifestPath Path, long Size, Sha256Hash Sha256, ManifestObject Object, FileKind Kind);
