// <copyright file="IServerStatusProbe.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Launch;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>Asks for the state of the server.</summary>
public interface IServerStatusProbe
{
    /// <summary>Gets the state.</summary>
    /// <param name="server">The server.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The state.</returns>
    /// <remarks>Web status URL first (2 s timeout); else a TCP connect to the endpoint (2 s). Never throws.</remarks>
    ValueTask<ServerStatus> GetAsync(ServerEndpoint server, CancellationToken cancellationToken);
}
