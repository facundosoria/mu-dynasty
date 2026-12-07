// <copyright file="ObjectEncoding.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>The encoding of a stored object.</summary>
public enum ObjectEncoding
{
    /// <summary>The stored bytes are the file bytes.</summary>
    Identity,

    /// <summary>The stored bytes are a zstd frame of the file bytes.</summary>
    Zstd,
}
