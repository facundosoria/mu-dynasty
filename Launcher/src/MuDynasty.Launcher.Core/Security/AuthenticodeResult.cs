// <copyright file="AuthenticodeResult.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

/// <summary>The outcome of an Authenticode check.</summary>
public enum AuthenticodeResult
{
    /// <summary>Signed by a pinned publisher.</summary>
    Valid,

    /// <summary>The file has no signature.</summary>
    NotSigned,

    /// <summary>WinVerifyTrust failed (tampered, untrusted chain, revoked).</summary>
    InvalidSignature,

    /// <summary>The signature is valid, but not of a pinned publisher.</summary>
    WrongPublisher,
}
