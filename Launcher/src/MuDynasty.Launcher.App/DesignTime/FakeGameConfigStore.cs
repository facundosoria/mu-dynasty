// <copyright file="FakeGameConfigStore.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.DesignTime;

using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;

/// <summary>Keeps the settings of the game in memory.</summary>
public sealed class FakeGameConfigStore : IGameConfigStore
{
    /// <summary>Gets the current settings.</summary>
    public GameSettings Settings { get; private set; } = new(1920, 1080, true, "Spn", 8, 5);

    /// <summary>Gets the server which was written last.</summary>
    public ServerEndpoint? Server { get; private set; }

    /// <inheritdoc />
    public string GetConfigPath(ClientInfo client)
    {
        ArgumentNullException.ThrowIfNull(client);
        return @"%APPDATA%\MuMain\" + client.UserFolderName + @"\config.ini";
    }

    /// <inheritdoc />
    public ValueTask<GameSettings> ReadAsync(ClientInfo client, CancellationToken cancellationToken) =>
        ValueTask.FromResult(this.Settings);

    /// <inheritdoc />
    public ValueTask WriteAsync(ClientInfo client, GameSettings settings, ServerEndpoint server, CancellationToken cancellationToken)
    {
        this.Settings = settings;
        this.Server = server;
        return ValueTask.CompletedTask;
    }
}
