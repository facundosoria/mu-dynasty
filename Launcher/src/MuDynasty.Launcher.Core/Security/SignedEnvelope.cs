// <copyright file="SignedEnvelope.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

using System.Text.Json;
using MuDynasty.Launcher.Core.Manifest;

/// <summary>The envelope shared by manifests and keys documents: the exact payload bytes and their signatures.</summary>
internal sealed class SignedEnvelope
{
    private const string Format = "mu-dynasty-envelope/1";
    private const string Algorithm = "ed25519";
    private const int MaxSignatures = 4;
    private const int SignatureLength = 64;

    private SignedEnvelope(EnvelopeError error, string detail, byte[] payload, IReadOnlyList<EnvelopeSignature> signatures)
    {
        this.Error = error;
        this.Detail = detail;
        this.Payload = payload;
        this.Signatures = signatures;
    }

    /// <summary>Gets the parse error.</summary>
    public EnvelopeError Error { get; }

    /// <summary>Gets the detail of an error, for the logs.</summary>
    public string Detail { get; }

    /// <summary>Gets the signed bytes.</summary>
    public byte[] Payload { get; }

    /// <summary>Gets the signatures, which are not verified yet.</summary>
    public IReadOnlyList<EnvelopeSignature> Signatures { get; }

    /// <summary>Parses an envelope.</summary>
    /// <param name="utf8">The envelope bytes, already limited in size.</param>
    /// <returns>The envelope, or the error.</returns>
    public static SignedEnvelope Parse(ReadOnlyMemory<byte> utf8)
    {
        try
        {
            using var json = StrictJson.Parse(utf8);
            var root = json.RootElement;
            if (!TryGetString(root, "format", out var format))
            {
                return Fail(EnvelopeError.Malformed, "The envelope has no format.");
            }

            if (format != Format)
            {
                return Fail(EnvelopeError.UnsupportedFormat, "Unknown envelope format.");
            }

            if (!TryGetString(root, "payload", out var payloadText)
                || !StrictBase64.TryDecode(payloadText, out var payload)
                || payload.Length == 0)
            {
                return Fail(EnvelopeError.Malformed, "The payload is not base64.");
            }

            if (!root.TryGetProperty("signatures", out var array)
                || array.ValueKind != JsonValueKind.Array
                || array.GetArrayLength() is < 1 or > MaxSignatures)
            {
                return Fail(EnvelopeError.Malformed, $"An envelope has 1 to {MaxSignatures} signatures.");
            }

            var signatures = new List<EnvelopeSignature>();
            foreach (var item in array.EnumerateArray())
            {
                if (!TryGetString(item, "keyId", out var keyId)
                    || !KeyIdFormat.IsValid(keyId)
                    || !TryGetString(item, "alg", out var algorithm)
                    || algorithm != Algorithm
                    || !TryGetString(item, "sig", out var signatureText)
                    || !StrictBase64.TryDecode(signatureText, out var signature)
                    || signature.Length != SignatureLength)
                {
                    return Fail(EnvelopeError.Malformed, "Invalid signature entry.");
                }

                signatures.Add(new EnvelopeSignature(keyId, signature));
            }

            return new SignedEnvelope(EnvelopeError.None, string.Empty, payload, signatures);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            return Fail(EnvelopeError.Malformed, exception.Message);
        }
    }

    private static SignedEnvelope Fail(EnvelopeError error, string detail) => new(error, detail, [], []);

    private static bool TryGetString(JsonElement element, string name, out string value)
    {
        value = string.Empty;
        if (element.ValueKind != JsonValueKind.Object
            || !element.TryGetProperty(name, out var property)
            || property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = property.GetString()!;
        return true;
    }
}
