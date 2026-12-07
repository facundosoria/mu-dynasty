// <copyright file="PublishingKey.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>A key which signs manifests, as listed by the keys document.</summary>
/// <param name="KeyId">The name of the key.</param>
/// <param name="PublicKey">The 32 bytes of the public key.</param>
/// <param name="Channels">The channels which the key may sign.</param>
/// <param name="Roles">What the key may sign.</param>
/// <param name="NotAfter">When the key expires.</param>
public sealed record PublishingKey(
    string KeyId,
    ReadOnlyMemory<byte> PublicKey,
    IReadOnlySet<ManifestChannel> Channels,
    KeyRoles Roles,
    DateTimeOffset NotAfter);
