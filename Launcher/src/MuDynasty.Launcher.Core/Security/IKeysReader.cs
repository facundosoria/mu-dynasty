// <copyright file="IKeysReader.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

/// <summary>Pure, like IManifestReader. Roots come from TrustedKeyRing (compiled).</summary>
public interface IKeysReader
{
    /// <summary>Reads and verifies a keys envelope.</summary>
    /// <param name="envelopeBytes">The envelope as received.</param>
    /// <param name="options">The expectations.</param>
    /// <returns>The verified keys.</returns>
    /// <exception cref="KeysRejectedException">When anything fails.</exception>
    VerifiedKeys Read(ReadOnlySpan<byte> envelopeBytes, KeysReadOptions options);
}
