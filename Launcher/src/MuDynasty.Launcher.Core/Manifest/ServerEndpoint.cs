// <copyright file="ServerEndpoint.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>The game server which the client connects to.</summary>
/// <param name="Host">The host name or address.</param>
/// <param name="Port">The port of the connect server.</param>
public sealed record ServerEndpoint(string Host, int Port);
