// <copyright file="IManifestReader.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

using MuDynasty.Launcher.Core.Security;

/// <summary>Parses and verifies an envelope. Pure: no I/O, no clock (the time comes in the options).</summary>
public interface IManifestReader
{
    /// <summary>Reads and verifies a manifest envelope.</summary>
    /// <param name="envelopeBytes">The envelope as received.</param>
    /// <param name="options">The expectations.</param>
    /// <param name="keys">The verified keys document which tells who may sign.</param>
    /// <returns>The verified manifest.</returns>
    /// <remarks>
    /// The valid signatures together must cover the client and executables roles, plus the launcher and
    /// integrity roles when the manifest has those blocks.
    /// </remarks>
    /// <exception cref="ManifestRejectedException">When anything fails.</exception>
    VerifiedManifest Read(ReadOnlySpan<byte> envelopeBytes, ManifestReadOptions options, VerifiedKeys keys);
}
