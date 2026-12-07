// <copyright file="IGameConfigStore.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Launch;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>Reads and writes the config.ini of the game.</summary>
public interface IGameConfigStore
{
    /// <summary>Gets %APPDATA%\MuMain\&lt;userFolderName&gt;\config.ini (plan §1.1).</summary>
    /// <param name="client">The client.</param>
    /// <returns>The path.</returns>
    string GetConfigPath(ClientInfo client);

    /// <summary>Reads the settings.</summary>
    /// <param name="client">The client.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The settings.</returns>
    ValueTask<GameSettings> ReadAsync(ClientInfo client, CancellationToken cancellationToken);

    /// <summary>Writes the settings and the server.</summary>
    /// <param name="client">The client.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="server">The server.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    /// <remarks>
    /// Rewrites only [Window] Width/Height/Windowed, [LOGIN] Language, [Audio] SoundVolume/MusicVolume and
    /// [CONNECTION SETTINGS] ServerIP/ServerPort. Keeps every other line, comment, section and the encoding;
    /// writes to a temp file and replaces atomically. Creates the file (with the folder) if it does not exist.
    /// </remarks>
    ValueTask WriteAsync(ClientInfo client, GameSettings settings, ServerEndpoint server, CancellationToken cancellationToken);
}
