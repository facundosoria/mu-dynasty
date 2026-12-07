// <copyright file="VerifiedKeys.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>A keys document whose root signature and rules were checked.</summary>
/// <param name="Document">The document.</param>
/// <param name="RootKeyId">The root key which signed it.</param>
/// <param name="PayloadSha256">The hash of the signed payload.</param>
public sealed record VerifiedKeys(KeysDocument Document, string RootKeyId, Sha256Hash PayloadSha256);
