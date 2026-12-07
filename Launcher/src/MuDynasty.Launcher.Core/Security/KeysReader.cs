// <copyright file="KeysReader.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

using System.Security.Cryptography;
using System.Text.Json;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Manifest;

/// <summary>Verifies the root signature of a keys envelope and the rules of its keys.</summary>
internal sealed class KeysReader : IKeysReader
{
    private const int SupportedSchema = 1;
    private const int PublicKeyLength = 32;
    private const int MaxKeys = 32;
    private const int MaxRevoked = 256;

    private readonly TrustedKeyRing _roots;
    private readonly ISignatureVerifier _signatureVerifier;
    private readonly LauncherLimits _limits;

    /// <summary>Initializes a new instance of the <see cref="KeysReader"/> class.</summary>
    /// <param name="roots">The root keys.</param>
    /// <param name="signatureVerifier">The signature verifier.</param>
    /// <param name="limits">The size limits.</param>
    public KeysReader(TrustedKeyRing roots, ISignatureVerifier signatureVerifier, LauncherLimits limits)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(signatureVerifier);
        ArgumentNullException.ThrowIfNull(limits);
        this._roots = roots;
        this._signatureVerifier = signatureVerifier;
        this._limits = limits;
    }

    /// <inheritdoc />
    public VerifiedKeys Read(ReadOnlySpan<byte> envelopeBytes, KeysReadOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (envelopeBytes.Length > this._limits.MaxKeysBytes)
        {
            throw Reject(KeysRejectionReason.EnvelopeTooLarge, $"The envelope has {envelopeBytes.Length} bytes.");
        }

        var envelope = SignedEnvelope.Parse(envelopeBytes.ToArray());
        if (envelope.Error != EnvelopeError.None)
        {
            throw Reject(KeysRejectionReason.MalformedEnvelope, envelope.Detail);
        }

        var rootKeyId = this.FindRootSigner(envelope);
        var document = ParsePayload(envelope.Payload);
        var (publishedAt, expiresAt) = CheckVersionAndDates(document, options);
        var revoked = BuildRevoked(document.Revoked);
        var keys = this.BuildKeys(document.Keys, revoked);
        var minimumSequences = BuildMinimumSequences(document.MinimumManifestSequence);

        var result = new KeysDocument(
            SupportedSchema,
            ProductNames.Client,
            document.Version,
            publishedAt,
            expiresAt,
            keys,
            revoked,
            minimumSequences);
        return new VerifiedKeys(result, rootKeyId, Sha256Hash.FromBytes(SHA256.HashData(envelope.Payload)));
    }

    private static KeysRejectedException Reject(KeysRejectionReason reason, string detail) => new(reason, detail);

    private static KeysRejectedException Malformed(string detail) => Reject(KeysRejectionReason.MalformedPayload, detail);

    private static KeysDocumentJson.Root ParsePayload(byte[] payload)
    {
        try
        {
            using var json = StrictJson.Parse(payload);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("schema", out var schema)
                || schema.ValueKind != JsonValueKind.Number
                || !schema.TryGetInt64(out var schemaVersion))
            {
                throw Malformed("The payload is not an object with an integer schema.");
            }

            if (schemaVersion != SupportedSchema)
            {
                throw Reject(KeysRejectionReason.UnsupportedSchema, $"Schema {schemaVersion} is not supported.");
            }

            if (!root.TryGetProperty("product", out var product) || product.ValueKind != JsonValueKind.String)
            {
                throw Malformed("The text 'product' is missing.");
            }

            if (product.GetString() != ProductNames.Client)
            {
                throw Reject(KeysRejectionReason.WrongProduct, "The document belongs to another product.");
            }

            return root.Deserialize(KeysJsonContext.Default.Root) ?? throw Malformed("The payload is empty.");
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException)
        {
            throw Malformed(exception.Message);
        }
    }

    private static (DateTimeOffset PublishedAt, DateTimeOffset ExpiresAt) CheckVersionAndDates(KeysDocumentJson.Root document, KeysReadOptions options)
    {
        if (document.Version < 1)
        {
            throw Malformed("The version starts at 1.");
        }

        if (document.Version < options.MinimumVersion)
        {
            throw Reject(KeysRejectionReason.VersionRollback, $"Version {document.Version} is lower than {options.MinimumVersion}.");
        }

        if (!UtcTimestamp.TryParse(document.PublishedAt, out var publishedAt)
            || !UtcTimestamp.TryParse(document.ExpiresAt, out var expiresAt)
            || publishedAt >= expiresAt)
        {
            throw Malformed("The dates must be written as yyyy-MM-ddTHH:mm:ssZ, publication first.");
        }

        if (publishedAt - options.Now > options.ClockSkewTolerance)
        {
            throw Reject(KeysRejectionReason.NotYetValid, $"Published at {document.PublishedAt}.");
        }

        if (options.Now - expiresAt > options.ClockSkewTolerance)
        {
            throw Reject(KeysRejectionReason.Expired, $"Expired at {document.ExpiresAt}.");
        }

        return (publishedAt, expiresAt);
    }

    private static HashSet<string> BuildRevoked(List<string> ids)
    {
        if (ids.Count > MaxRevoked || !ids.All(id => id is not null && KeyIdFormat.IsValid(id)))
        {
            throw Malformed("Invalid list of revoked keys.");
        }

        return new HashSet<string>(ids, StringComparer.Ordinal);
    }

    private static Dictionary<ManifestChannel, long> BuildMinimumSequences(Dictionary<string, long> values)
    {
        var result = new Dictionary<ManifestChannel, long>();
        foreach (var (name, sequence) in values)
        {
            if (!ChannelNames.TryParse(name, out var channel) || sequence < 0)
            {
                throw Malformed("Invalid minimum manifest sequence.");
            }

            result.Add(channel, sequence);
        }

        return result;
    }

    private static HashSet<ManifestChannel> BuildChannels(List<string> names)
    {
        var channels = new HashSet<ManifestChannel>();
        foreach (var name in names)
        {
            channels.Add(ChannelNames.TryParse(name, out var channel) ? channel : throw Malformed("Unknown channel of a key."));
        }

        return channels;
    }

    private static KeyRoles BuildRoles(List<string> names)
    {
        return names.Aggregate(KeyRoles.None, (roles, name) => roles | name switch
        {
            "client" => KeyRoles.Client,
            "launcher" => KeyRoles.Launcher,
            "integrity" => KeyRoles.Integrity,
            "executables" => KeyRoles.Executables,
            _ => throw Malformed("Unknown role of a key."),
        });
    }

    private string FindRootSigner(SignedEnvelope envelope)
    {
        var message = SignatureDomain.BuildKeysMessage(envelope.Payload);
        foreach (var signature in envelope.Signatures)
        {
            if (this._roots.TryGet(signature.KeyId, out var root)
                && this._signatureVerifier.Verify(root.PublicKey.Span, message, signature.Signature))
            {
                return root.KeyId;
            }
        }

        throw Reject(KeysRejectionReason.NoTrustedRootSignature, "No signature of a root key verifies.");
    }

    private List<PublishingKey> BuildKeys(List<KeysDocumentJson.Key> documents, HashSet<string> revoked)
    {
        if (documents.Count is 0 or > MaxKeys)
        {
            throw Malformed($"A document lists 1 to {MaxKeys} keys.");
        }

        var keys = new List<PublishingKey>(documents.Count);
        foreach (var document in documents)
        {
            if (document is null || !KeyIdFormat.IsValid(document.KeyId))
            {
                throw Malformed("Invalid key entry.");
            }

            if (!UtcTimestamp.TryParse(document.NotAfter, out var notAfter))
            {
                throw Malformed("Invalid expiration of a key.");
            }

            var channels = BuildChannels(document.Channels);
            var roles = BuildRoles(document.Roles);
            var id = document.KeyId;
            if (!StrictBase64.TryDecode(document.PublicKey, out var publicKey) || publicKey.Length != PublicKeyLength)
            {
                throw InvalidKey(id, $"does not have {PublicKeyLength} bytes");
            }

            if (keys.Any(key => key.KeyId == id || key.PublicKey.Span.SequenceEqual(publicKey)))
            {
                throw InvalidKey(id, "repeats the id or the public key of another key");
            }

            if (this._roots.TryGet(id, out _) || this._roots.Keys.Any(root => root.PublicKey.Span.SequenceEqual(publicKey)))
            {
                throw InvalidKey(id, "is a root key");
            }

            if (revoked.Contains(id))
            {
                throw InvalidKey(id, "is revoked but listed as active");
            }

            if (channels.Count == 0 || roles == KeyRoles.None)
            {
                throw InvalidKey(id, "has no channel or no role");
            }

            if (roles.HasFlag(KeyRoles.Client) && roles.HasFlag(KeyRoles.Executables))
            {
                throw InvalidKey(id, "holds both the client and the executables roles");
            }

            keys.Add(new PublishingKey(id, publicKey, channels, roles, notAfter));
        }

        return keys;

        static KeysRejectedException InvalidKey(string id, string problem)
            => Reject(KeysRejectionReason.InvalidKey, $"The key '{id}' {problem}.");
    }
}
