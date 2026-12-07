// <copyright file="KeysReaderFactory.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

using MuDynasty.Launcher.Core.Configuration;

/// <summary>Creates a keys reader without dependency injection, for the publisher and the tests.</summary>
public static class KeysReaderFactory
{
    /// <summary>Creates a keys reader.</summary>
    /// <param name="roots">The root keys which may sign a keys document.</param>
    /// <param name="limits">The size limits.</param>
    /// <returns>The reader.</returns>
    public static IKeysReader Create(TrustedKeyRing roots, LauncherLimits limits)
        => new KeysReader(roots, new Ed25519SignatureVerifier(), limits);
}
