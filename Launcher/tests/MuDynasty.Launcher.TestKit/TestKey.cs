// <copyright file="TestKey.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

using System.Security.Cryptography;
using MuDynasty.Launcher.Core.Security;
using Org.BouncyCastle.Crypto.Parameters;

/// <summary>A test key pair. Its seed is derived from its id, so it is public knowledge and only good for tests.</summary>
public sealed class TestKey
{
    private readonly Ed25519PrivateKeyParameters _privateKey;

    /// <summary>Initializes a new instance of the <see cref="TestKey"/> class.</summary>
    /// <param name="keyId">The id of the key.</param>
    public TestKey(string keyId)
    {
        ArgumentNullException.ThrowIfNull(keyId);
        this.KeyId = keyId;
        var seed = SHA256.HashData(Encoding.UTF8.GetBytes("mu-dynasty test key: " + keyId));
        this._privateKey = new Ed25519PrivateKeyParameters(seed, 0);
        this.PublicKey = this._privateKey.GeneratePublicKey().GetEncoded();
    }

    /// <summary>Gets the id.</summary>
    public string KeyId { get; }

    /// <summary>Gets the 32 bytes of the public key.</summary>
    public ReadOnlyMemory<byte> PublicKey { get; }

    /// <summary>Gets the key as a trusted key.</summary>
    /// <returns>The trusted key.</returns>
    public TrustedKey ToTrustedKey() => new(this.KeyId, this.PublicKey);

    /// <summary>Signs a message as it is.</summary>
    /// <param name="message">The message.</param>
    /// <returns>The 64 bytes of the signature.</returns>
    public byte[] SignRaw(byte[] message)
    {
        ArgumentNullException.ThrowIfNull(message);
        var signature = new byte[Org.BouncyCastle.Math.EC.Rfc8032.Ed25519.SignatureSize];
        this._privateKey.Sign(
            Org.BouncyCastle.Math.EC.Rfc8032.Ed25519.Algorithm.Ed25519,
            null,
            message,
            0,
            message.Length,
            signature,
            0);
        return signature;
    }
}
