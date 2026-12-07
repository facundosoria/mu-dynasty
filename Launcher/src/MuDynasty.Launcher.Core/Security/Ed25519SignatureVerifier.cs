// <copyright file="Ed25519SignatureVerifier.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

using Org.BouncyCastle.Math.EC.Rfc8032;

/// <summary>Ed25519 verification with BouncyCastle (ADR-L006).</summary>
internal sealed class Ed25519SignatureVerifier : ISignatureVerifier
{
    /// <inheritdoc />
    public bool Verify(ReadOnlySpan<byte> publicKey, ReadOnlySpan<byte> message, ReadOnlySpan<byte> signature)
    {
        if (publicKey.Length != Ed25519.PublicKeySize || signature.Length != Ed25519.SignatureSize)
        {
            return false;
        }

        return Ed25519.Verify(signature.ToArray(), 0, publicKey.ToArray(), 0, message.ToArray(), 0, message.Length);
    }
}
