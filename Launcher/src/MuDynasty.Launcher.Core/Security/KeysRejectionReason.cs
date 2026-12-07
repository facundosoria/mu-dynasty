// <copyright file="KeysRejectionReason.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

/// <summary>Why a keys document was rejected.</summary>
public enum KeysRejectionReason
{
    /// <summary>The envelope is larger than the limit (64 KB).</summary>
    EnvelopeTooLarge,

    /// <summary>The envelope is not a well formed envelope of a known format.</summary>
    MalformedEnvelope,

    /// <summary>No signature from a compiled root key verifies with the keys domain.</summary>
    NoTrustedRootSignature,

    /// <summary>The payload is not the expected JSON document.</summary>
    MalformedPayload,

    /// <summary>The schema version is not supported.</summary>
    UnsupportedSchema,

    /// <summary>The document belongs to another product.</summary>
    WrongProduct,

    /// <summary>The version is lower than the lowest accepted one.</summary>
    VersionRollback,

    /// <summary>The publication date is in the future.</summary>
    NotYetValid,

    /// <summary>The document expired.</summary>
    Expired,

    /// <summary>
    /// A key has a wrong length, a duplicate id or public key, is also a root key, is revoked but listed as active,
    /// has no channel or role, or holds both the client and executables roles.
    /// </summary>
    InvalidKey,
}
