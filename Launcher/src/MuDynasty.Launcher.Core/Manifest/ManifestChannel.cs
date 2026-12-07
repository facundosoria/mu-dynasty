// <copyright file="ManifestChannel.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>The distribution channel of a manifest.</summary>
public enum ManifestChannel
{
    /// <summary>The channel which the players use.</summary>
    Stable,

    /// <summary>The channel for testing a version before it is published to the players.</summary>
    Test,
}
