// <copyright file="EnvelopeWriter.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Signing;

using System.Text.Encodings.Web;
using System.Text.Json;
using MuDynasty.Launcher.Core.Security;

/// <summary>Builds signed envelopes. Each document type has its own signature domain.</summary>
internal static class EnvelopeWriter
{
    /// <summary>Signs a manifest payload.</summary>
    /// <param name="payload">The exact bytes of the manifest.</param>
    /// <param name="signers">The keys.</param>
    /// <returns>The envelope.</returns>
    public static byte[] SignManifest(byte[] payload, params SigningKey[] signers)
        => Write(payload, SignatureDomain.BuildManifestMessage(payload), signers);

    /// <summary>Signs a keys document.</summary>
    /// <param name="payload">The exact bytes of the document.</param>
    /// <param name="root">The root key.</param>
    /// <returns>The envelope.</returns>
    public static byte[] SignKeys(byte[] payload, SigningKey root)
        => Write(payload, SignatureDomain.BuildKeysMessage(payload), [root]);

    private static byte[] Write(byte[] payload, byte[] message, SigningKey[] signers)
    {
        using var stream = new MemoryStream();

        // The relaxed encoder keeps the '+' of base64 readable.
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            writer.WriteStartObject();
            writer.WriteString("format", "mu-dynasty-envelope/1");
            writer.WriteBase64String("payload", payload);
            writer.WriteStartArray("signatures");
            foreach (var signer in signers)
            {
                writer.WriteStartObject();
                writer.WriteString("keyId", signer.KeyId);
                writer.WriteString("alg", "ed25519");
                writer.WriteString("sig", Convert.ToBase64String(signer.Sign(message)));
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return stream.ToArray();
    }
}
