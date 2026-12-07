// <copyright file="FileFinding.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Scanning;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>The state of one manifest file.</summary>
/// <param name="File">The manifest file.</param>
/// <param name="State">Its state.</param>
public sealed record FileFinding(ManifestFile File, FileState State);
