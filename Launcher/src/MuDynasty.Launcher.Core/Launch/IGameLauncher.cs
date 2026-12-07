// <copyright file="IGameLauncher.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Launch;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Storage;

/// <summary>Starts the verified game.</summary>
public interface IGameLauncher
{
    /// <summary>Verifies the executables and starts the game.</summary>
    /// <param name="manifest">The manifest.</param>
    /// <param name="layout">The installation.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The session.</returns>
    /// <remarks>
    /// Opens every Executable with FileShare.Read, hashes it, keeps the handles until the process started,
    /// inspects the game folder for extra files, then starts the entry by absolute path: UseShellExecute=false,
    /// WorkingDirectory=game folder, environment without inherited MU_* variables.
    /// </remarks>
    /// <exception cref="ExecutableMismatchException">When a hash differs; nothing is started.</exception>
    /// <exception cref="ExtraFilesBlockedException">When an extra file blocks; nothing is started.</exception>
    ValueTask<GameSession> LaunchAsync(VerifiedManifest manifest, InstallLayout layout, CancellationToken cancellationToken);
}
