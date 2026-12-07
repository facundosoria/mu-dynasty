// <copyright file="ManifestBuilderFile.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>A file which a <see cref="ManifestBuilder"/> publishes.</summary>
/// <param name="Path">The manifest path, which is not validated.</param>
/// <param name="Content">The file bytes.</param>
/// <param name="Kind">The kind.</param>
/// <param name="Encoding">How the file is stored in its pack.</param>
public sealed record ManifestBuilderFile(string Path, ReadOnlyMemory<byte> Content, FileKind Kind, ObjectEncoding Encoding);
