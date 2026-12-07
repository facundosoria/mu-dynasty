// <copyright file="TrustedKey.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

/// <summary>A trusted Ed25519 public key.</summary>
/// <param name="KeyId">The name of the key.</param>
/// <param name="PublicKey">The 32 bytes of the public key.</param>
public sealed record TrustedKey(string KeyId, ReadOnlyMemory<byte> PublicKey);
