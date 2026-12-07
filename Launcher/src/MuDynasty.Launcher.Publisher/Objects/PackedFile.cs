// <copyright file="PackedFile.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Objects;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Publisher.Building;

/// <summary>A file and where its stored bytes are.</summary>
/// <param name="File">The file.</param>
/// <param name="Object">Its range in a pack.</param>
internal sealed record PackedFile(PreparedFile File, ManifestObject Object);
