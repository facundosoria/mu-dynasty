// <copyright file="SigningKey.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Signing;

using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Math.EC.Rfc8032;

/// <summary>An unlocked Ed25519 private key.</summary>
internal sealed class SigningKey
{
    private readonly Ed25519PrivateKeyParameters _privateKey;

    /// <summary>Initializes a new instance of the <see cref="SigningKey"/> class.</summary>
    /// <param name="keyId">The id which the signatures carry.</param>
    /// <param name="privateKey">The private key.</param>
    public SigningKey(string keyId, Ed25519PrivateKeyParameters privateKey)
    {
        this.KeyId = keyId;
        this._privateKey = privateKey;
        this.PublicKey = privateKey.GeneratePublicKey().GetEncoded();
    }

    /// <summary>Gets the key id.</summary>
    public string KeyId { get; }

    /// <summary>Gets the 32 bytes of the public key.</summary>
    public ReadOnlyMemory<byte> PublicKey { get; }

    /// <summary>Signs a message, which already carries its domain.</summary>
    /// <param name="message">The message.</param>
    /// <returns>The 64 bytes of the signature.</returns>
    public byte[] Sign(byte[] message)
    {
        var signature = new byte[Ed25519.SignatureSize];
        this._privateKey.Sign(Ed25519.Algorithm.Ed25519, null, message, 0, message.Length, signature, 0);
        return signature;
    }
}
