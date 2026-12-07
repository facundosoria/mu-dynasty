// <copyright file="ManifestReader.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

using System.Security.Cryptography;
using System.Text.Json;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Security;

/// <summary>Verifies the signatures of an envelope and turns its payload into a <see cref="ClientManifest"/>.</summary>
internal sealed class ManifestReader : IManifestReader
{
    private const int SupportedSchema = 1;

    private readonly TrustedKeyRing _roots;
    private readonly ISignatureVerifier _signatureVerifier;
    private readonly LauncherLimits _limits;

    /// <summary>Initializes a new instance of the <see cref="ManifestReader"/> class.</summary>
    /// <param name="roots">The root keys, which never sign manifests.</param>
    /// <param name="signatureVerifier">The signature verifier.</param>
    /// <param name="limits">The size limits.</param>
    public ManifestReader(TrustedKeyRing roots, ISignatureVerifier signatureVerifier, LauncherLimits limits)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(signatureVerifier);
        ArgumentNullException.ThrowIfNull(limits);
        this._roots = roots;
        this._signatureVerifier = signatureVerifier;
        this._limits = limits;
    }

    /// <inheritdoc />
    public VerifiedManifest Read(ReadOnlySpan<byte> envelopeBytes, ManifestReadOptions options, VerifiedKeys keys)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(keys);

        if (envelopeBytes.Length > this._limits.MaxEnvelopeBytes)
        {
            throw Reject(ManifestRejectionReason.EnvelopeTooLarge, $"The envelope has {envelopeBytes.Length} bytes.");
        }

        var envelopeCopy = envelopeBytes.ToArray();
        var envelope = SignedEnvelope.Parse(envelopeCopy);
        if (envelope.Error != EnvelopeError.None)
        {
            var reason = envelope.Error == EnvelopeError.UnsupportedFormat
                ? ManifestRejectionReason.UnsupportedEnvelopeFormat
                : ManifestRejectionReason.MalformedEnvelope;
            throw Reject(reason, envelope.Detail);
        }

        var signers = this.VerifySignatures(envelope, options, keys.Document);
        if (envelope.Payload.Length > this._limits.MaxPayloadBytes)
        {
            throw Reject(ManifestRejectionReason.PayloadTooLarge, $"The payload has {envelope.Payload.Length} bytes.");
        }

        var document = ParsePayload(envelope.Payload, options.ExpectedChannel);
        var signer = CheckRoles(signers, options.ExpectedChannel, document.Launcher is not null);

        var (publishedAt, expiresAt) = ManifestRules.CheckDates(document, options);
        var minimumSequence = Math.Max(
            options.MinimumSequence,
            keys.Document.MinimumManifestSequence.GetValueOrDefault(options.ExpectedChannel));
        ManifestRules.CheckSequence(document.Sequence, minimumSequence);

        var manifest = new ManifestRules(this._limits).Build(document, options.ExpectedChannel, publishedAt, expiresAt);
        return new VerifiedManifest(manifest, envelopeCopy, signer, Sha256Hash.FromBytes(SHA256.HashData(envelope.Payload)));
    }

    private static ManifestRejectedException Reject(ManifestRejectionReason reason, string detail) => new(reason, detail);

    private static ManifestDocument.Root ParsePayload(byte[] payload, ManifestChannel expectedChannel)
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
                throw Reject(ManifestRejectionReason.MalformedPayload, "The payload is not an object with an integer schema.");
            }

            if (schemaVersion != SupportedSchema)
            {
                throw Reject(ManifestRejectionReason.UnsupportedSchema, $"Schema {schemaVersion} is not supported.");
            }

            if (RequireString(root, "product") != ProductNames.Client)
            {
                throw Reject(ManifestRejectionReason.WrongProduct, "The manifest belongs to another product.");
            }

            if (RequireString(root, "channel") != ChannelNames.Get(expectedChannel))
            {
                throw Reject(ManifestRejectionReason.WrongChannel, $"Expected the {ChannelNames.Get(expectedChannel)} channel.");
            }

            return root.Deserialize(ManifestJsonContext.Default.Root)
                ?? throw Reject(ManifestRejectionReason.MalformedPayload, "The payload is empty.");
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException)
        {
            throw Reject(ManifestRejectionReason.MalformedPayload, exception.Message);
        }
    }

    private static string RequireString(JsonElement root, string name)
    {
        return root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()!
            : throw Reject(ManifestRejectionReason.MalformedPayload, $"The text '{name}' is missing.");
    }

    private static string CheckRoles(Signers signers, ManifestChannel channel, bool hasLauncherBlock)
    {
        var usable = signers.Valid.Where(key => key.Channels.Contains(channel)).ToList();
        var granted = usable.Aggregate(KeyRoles.None, (roles, key) => roles | key.Roles);

        // The integrity block is mandatory in schema 1, so its role is always needed.
        var required = KeyRoles.Client | KeyRoles.Executables | KeyRoles.Integrity;
        if (hasLauncherBlock)
        {
            required |= KeyRoles.Launcher;
        }

        var missing = required & ~granted;
        if (missing == KeyRoles.None)
        {
            return usable.First(key => key.Roles.HasFlag(KeyRoles.Client)).KeyId;
        }

        var reason = signers switch
        {
            { Revoked: true } => ManifestRejectionReason.KeyRevoked,
            { Expired: true } => ManifestRejectionReason.KeyExpired,
            _ when usable.Count < signers.Valid.Count => ManifestRejectionReason.KeyNotAllowedForChannel,
            _ => ManifestRejectionReason.KeyMissingRole,
        };
        throw Reject(reason, $"No valid signature grants: {missing}.");
    }

    private Signers VerifySignatures(SignedEnvelope envelope, ManifestReadOptions options, KeysDocument document)
    {
        var message = SignatureDomain.BuildManifestMessage(envelope.Payload);
        var valid = new List<PublishingKey>();
        var revoked = false;
        var expired = false;
        foreach (var signature in envelope.Signatures)
        {
            // A revoked key is not listed with its public key, so its signature is only noted.
            if (document.Revoked.Contains(signature.KeyId))
            {
                revoked = true;
                continue;
            }

            var key = document.Keys.FirstOrDefault(candidate => candidate.KeyId == signature.KeyId);
            if (key is null
                || this._roots.Keys.Any(root => root.PublicKey.Span.SequenceEqual(key.PublicKey.Span))
                || !this._signatureVerifier.Verify(key.PublicKey.Span, message, signature.Signature))
            {
                continue;
            }

            if (key.NotAfter < options.Now - options.ClockSkewTolerance)
            {
                expired = true;
                continue;
            }

            valid.Add(key);
        }

        if (valid.Count == 0)
        {
            var reason = revoked
                ? ManifestRejectionReason.KeyRevoked
                : expired ? ManifestRejectionReason.KeyExpired : ManifestRejectionReason.NoTrustedSignature;
            throw Reject(reason, "No signature of a current publishing key verifies.");
        }

        return new Signers(valid, revoked, expired);
    }

    private sealed record Signers(IReadOnlyList<PublishingKey> Valid, bool Revoked, bool Expired);
}
