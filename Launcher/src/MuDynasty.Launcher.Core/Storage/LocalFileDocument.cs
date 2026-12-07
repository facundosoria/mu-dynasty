// <copyright file="LocalFileDocument.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

/// <summary>The JSON form of an installed file.</summary>
/// <param name="Path">The manifest path.</param>
/// <param name="Size">The size.</param>
/// <param name="LastWriteTimeUtc">The last write time.</param>
/// <param name="Sha256">The hash as lowercase hex.</param>
internal sealed record LocalFileDocument(string Path, long Size, DateTime LastWriteTimeUtc, string Sha256);
