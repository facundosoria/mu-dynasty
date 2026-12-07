// <copyright file="EnvelopeSignature.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

/// <summary>One signature of an envelope.</summary>
/// <param name="KeyId">The key which claims to have signed.</param>
/// <param name="Signature">The 64 bytes of the signature.</param>
internal sealed record EnvelopeSignature(string KeyId, byte[] Signature);
