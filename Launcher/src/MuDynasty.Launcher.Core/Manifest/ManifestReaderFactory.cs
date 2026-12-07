// <copyright file="ManifestReaderFactory.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Security;

/// <summary>Creates a manifest reader without dependency injection, for the publisher and the tests.</summary>
public static class ManifestReaderFactory
{
    /// <summary>Creates a manifest reader.</summary>
    /// <param name="keys">The root keys; a root key never counts as a manifest signer.</param>
    /// <param name="limits">The size limits.</param>
    /// <returns>The reader.</returns>
    public static IManifestReader Create(TrustedKeyRing keys, LauncherLimits limits)
        => new ManifestReader(keys, new Ed25519SignatureVerifier(), limits);
}
