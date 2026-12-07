// <copyright file="SignatureDomain.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

/// <summary>The domain prefixes which keep a signature of one kind of document from being valid for another.</summary>
public static class SignatureDomain
{
    /// <summary>Gets "mu-dynasty/manifest/v1" followed by a 0x00 byte.</summary>
    public static ReadOnlySpan<byte> ManifestV1 => "mu-dynasty/manifest/v1\0"u8;

    /// <summary>Gets "mu-dynasty/keys/v1" followed by a 0x00 byte.</summary>
    public static ReadOnlySpan<byte> KeysV1 => "mu-dynasty/keys/v1\0"u8;

    /// <summary>Builds the signed message of a manifest.</summary>
    /// <param name="payload">The payload bytes.</param>
    /// <returns>The manifest domain followed by the payload.</returns>
    public static byte[] BuildManifestMessage(ReadOnlySpan<byte> payload) => Concatenate(ManifestV1, payload);

    /// <summary>Builds the signed message of a keys document.</summary>
    /// <param name="payload">The payload bytes.</param>
    /// <returns>The keys domain followed by the payload.</returns>
    public static byte[] BuildKeysMessage(ReadOnlySpan<byte> payload) => Concatenate(KeysV1, payload);

    private static byte[] Concatenate(ReadOnlySpan<byte> domain, ReadOnlySpan<byte> payload)
    {
        var message = new byte[domain.Length + payload.Length];
        domain.CopyTo(message);
        payload.CopyTo(message.AsSpan(domain.Length));
        return message;
    }
}
