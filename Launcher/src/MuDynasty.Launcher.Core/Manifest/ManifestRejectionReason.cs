// <copyright file="ManifestRejectionReason.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>Why a manifest was rejected.</summary>
public enum ManifestRejectionReason
{
    /// <summary>The envelope is larger than the limit.</summary>
    EnvelopeTooLarge,

    /// <summary>The envelope is not a well formed envelope.</summary>
    MalformedEnvelope,

    /// <summary>The envelope format is unknown.</summary>
    UnsupportedEnvelopeFormat,

    /// <summary>No signature from a known key verifies.</summary>
    NoTrustedSignature,

    /// <summary>The payload is larger than the limit.</summary>
    PayloadTooLarge,

    /// <summary>The payload is not JSON, has duplicate keys or wrong types, or misses required fields.</summary>
    MalformedPayload,

    /// <summary>The schema version is not supported.</summary>
    UnsupportedSchema,

    /// <summary>The manifest belongs to another product.</summary>
    WrongProduct,

    /// <summary>The manifest belongs to another channel.</summary>
    WrongChannel,

    /// <summary>The publication date is in the future.</summary>
    NotYetValid,

    /// <summary>The manifest expired.</summary>
    Expired,

    /// <summary>The sequence is lower than the lowest accepted one.</summary>
    SequenceRollback,

    /// <summary>A file path is invalid.</summary>
    InvalidPath,

    /// <summary>Two files share a path, or a file and a folder do.</summary>
    DuplicatePath,

    /// <summary>The pack, range, hash, size, encoding or kind of a file is inconsistent.</summary>
    InconsistentFile,

    /// <summary>The client entry is not an executable of the manifest, or the client folder name is unsafe.</summary>
    InvalidEntry,

    /// <summary>A URL is not acceptable.</summary>
    InvalidUrl,

    /// <summary>A count or a size is over its limit.</summary>
    LimitsExceeded,

    /// <summary>A signature which was needed belongs to a revoked key.</summary>
    KeyRevoked,

    /// <summary>A signature which was needed belongs to an expired key.</summary>
    KeyExpired,

    /// <summary>A signature which was needed belongs to a key which may not sign this channel.</summary>
    KeyNotAllowedForChannel,

    /// <summary>The valid signatures do not cover every role which the manifest needs.</summary>
    KeyMissingRole,

    /// <summary>
    /// Two ranges of a pack overlap partially, or share a range while describing different data.
    /// </summary>
    OverlappingPackRange,
}
