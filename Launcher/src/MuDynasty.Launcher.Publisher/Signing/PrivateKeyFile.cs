// <copyright file="PrivateKeyFile.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Signing;

using System.Security.Cryptography;
using Org.BouncyCastle.Asn1.Nist;
using Org.BouncyCastle.Asn1.Pkcs;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Pkcs;
using Org.BouncyCastle.Security;

/// <summary>An Ed25519 private key as encrypted PKCS#8 (PBES2, PBKDF2 with SHA-256, AES-256-CBC) in PEM.</summary>
internal static class PrivateKeyFile
{
    /// <summary>The PBKDF2 iterations of new files.</summary>
    public const int DefaultIterations = 600_000;

    /// <summary>The shortest password of a new file.</summary>
    public const int MinPasswordLength = 12;

    private const string PemLabel = "ENCRYPTED PRIVATE KEY";
    private const int SaltLength = 16;
    private const long MaxFileLength = 16 * 1024;

    /// <summary>Creates a new key and writes it. An existing file is never replaced.</summary>
    /// <param name="path">The new file.</param>
    /// <param name="keyId">The id of the key.</param>
    /// <param name="password">The password which protects the file.</param>
    /// <param name="iterations">The PBKDF2 iterations.</param>
    /// <returns>The new key.</returns>
    public static SigningKey Create(string path, string keyId, char[] password, int iterations)
    {
        if (password.Length < MinPasswordLength)
        {
            throw PublisherException.Usage($"The password needs at least {MinPasswordLength} characters.");
        }

        var random = new SecureRandom();
        var privateKey = new Ed25519PrivateKeyParameters(random);
        var salt = RandomNumberGenerator.GetBytes(SaltLength);
        var encrypted = EncryptedPrivateKeyInfoFactory.CreateEncryptedPrivateKeyInfo(
            NistObjectIdentifiers.IdAes256Cbc,
            PkcsObjectIdentifiers.IdHmacWithSha256,
            password,
            salt,
            iterations,
            random,
            privateKey);
        var pem = PemEncoding.WriteString(PemLabel, encrypted.GetEncoded()) + "\r\n";

        var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using (stream)
        {
            stream.Write(Encoding.ASCII.GetBytes(pem));
        }

        return new SigningKey(keyId, privateKey);
    }

    /// <summary>Reads and unlocks a key.</summary>
    /// <param name="path">The file.</param>
    /// <param name="keyId">The id of the key.</param>
    /// <param name="password">The password.</param>
    /// <returns>The key.</returns>
    public static SigningKey Load(string path, string keyId, char[] password)
    {
        var info = new FileInfo(path);
        if (!info.Exists)
        {
            throw PublisherException.Signature($"The key file of '{keyId}' does not exist: {path}");
        }

        if (info.Length > MaxFileLength)
        {
            throw PublisherException.Signature($"The key file of '{keyId}' is too large to be a key.");
        }

        var text = File.ReadAllText(path, Encoding.ASCII);
        if (!PemEncoding.TryFind(text, out var fields) || text[fields.Label] != PemLabel)
        {
            throw PublisherException.Signature($"The key file of '{keyId}' is not an encrypted PKCS#8 key in PEM.");
        }

        var data = Convert.FromBase64String(text[fields.Base64Data]);
        try
        {
            return PrivateKeyFactory.DecryptKey(password, data) is Ed25519PrivateKeyParameters privateKey
                ? new SigningKey(keyId, privateKey)
                : throw PublisherException.Signature($"The key '{keyId}' is not an Ed25519 key.");
        }
        catch (Exception exception) when (exception is not PublisherException)
        {
            // The library reports a wrong password with several exception types; none of them is shown.
            throw PublisherException.Signature($"The key '{keyId}' cannot be unlocked: wrong password or damaged file.");
        }
    }
}
