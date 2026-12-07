// <copyright file="VerifiedManifest.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>A manifest whose signature, schema and rules were checked.</summary>
/// <param name="Manifest">The manifest.</param>
/// <param name="EnvelopeBytes">The envelope as it was received.</param>
/// <param name="KeyId">The publishing key which signed with the client role.</param>
/// <param name="PayloadSha256">The hash of the signed payload.</param>
public sealed record VerifiedManifest(
    ClientManifest Manifest,
    ReadOnlyMemory<byte> EnvelopeBytes,
    string KeyId,
    Sha256Hash PayloadSha256);
