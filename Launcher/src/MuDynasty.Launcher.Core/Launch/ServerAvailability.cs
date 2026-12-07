// <copyright file="ServerAvailability.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Launch;

/// <summary>Whether the game server can be played.</summary>
public enum ServerAvailability
{
    /// <summary>Not known.</summary>
    Unknown,

    /// <summary>The server is up.</summary>
    Online,

    /// <summary>The server is in maintenance.</summary>
    Maintenance,

    /// <summary>The server is down.</summary>
    Offline,
}
