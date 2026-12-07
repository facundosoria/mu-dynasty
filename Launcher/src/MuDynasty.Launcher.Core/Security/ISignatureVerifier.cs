// <copyright file="ISignatureVerifier.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

/// <summary>Verifies Ed25519 signatures.</summary>
public interface ISignatureVerifier
{
    /// <summary>Verifies a signature.</summary>
    /// <param name="publicKey">The 32 bytes of the public key.</param>
    /// <param name="message">The signed message.</param>
    /// <param name="signature">The 64 bytes of the signature.</param>
    /// <returns><see langword="true"/> if the signature is valid; wrong lengths are just invalid.</returns>
    bool Verify(ReadOnlySpan<byte> publicKey, ReadOnlySpan<byte> message, ReadOnlySpan<byte> signature);
}
