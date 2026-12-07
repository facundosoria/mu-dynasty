// <copyright file="Channels.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>The names of the channels in the documents.</summary>
internal static class Channels
{
    /// <summary>Gets every channel.</summary>
    public static IReadOnlyList<ManifestChannel> All { get; } = [ManifestChannel.Stable, ManifestChannel.Test];

    /// <summary>The name of a channel.</summary>
    /// <param name="channel">The channel.</param>
    /// <returns>The name.</returns>
    public static string Name(ManifestChannel channel) => channel == ManifestChannel.Test ? "test" : "stable";

    /// <summary>The channel of a name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The channel.</returns>
    public static ManifestChannel Parse(string name) => name switch
    {
        "stable" => ManifestChannel.Stable,
        "test" => ManifestChannel.Test,
        _ => throw PublisherException.Usage($"'{name}' is not a channel. Use stable or test."),
    };
}
