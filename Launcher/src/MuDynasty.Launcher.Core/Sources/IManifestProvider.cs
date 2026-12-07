// <copyright file="IManifestProvider.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Sources;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>Obtains the current manifest from the configured sources.</summary>
public interface IManifestProvider
{
    /// <summary>Gets the latest manifest.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The verified manifest.</returns>
    /// <remarks>
    /// Tries every source in order. Returns the first manifest which verifies with
    /// MinimumSequence = max(state.LastSequence, CompiledMinimumSequence), and stores its sequence as LastSequence.
    /// Before the manifest it gets keys.json from KeysUrls (same host checks and limits), verifies it with
    /// IKeysReader and MinimumVersion = max(state.LastKeysVersion, CompiledMinimumKeysVersion), stores
    /// LastKeysVersion, and passes the VerifiedKeys to IManifestReader. If no keys source verifies but state holds a
    /// cached keys.json that still verifies and is not expired, that one is used.
    /// </remarks>
    /// <exception cref="ManifestUnavailableException">When no source gives a valid manifest.</exception>
    ValueTask<VerifiedManifest> GetLatestAsync(CancellationToken cancellationToken);
}
