// <copyright file="ChannelNames.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>The written form of the channels.</summary>
internal static class ChannelNames
{
    /// <summary>Gets the written form of a channel.</summary>
    /// <param name="channel">The channel.</param>
    /// <returns>The name.</returns>
    public static string Get(ManifestChannel channel) => channel switch
    {
        ManifestChannel.Stable => "stable",
        ManifestChannel.Test => "test",
        _ => throw new ArgumentOutOfRangeException(nameof(channel), channel, "Unknown channel."),
    };

    /// <summary>Tries to parse the written form of a channel, case-sensitive.</summary>
    /// <param name="name">The name.</param>
    /// <param name="channel">The channel.</param>
    /// <returns><see langword="true"/> if the name is known.</returns>
    public static bool TryParse(string? name, out ManifestChannel channel)
    {
        channel = name == "test" ? ManifestChannel.Test : ManifestChannel.Stable;
        return name is "stable" or "test";
    }
}
