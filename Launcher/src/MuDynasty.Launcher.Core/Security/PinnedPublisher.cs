// <copyright file="PinnedPublisher.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

/// <summary>A publisher whose Authenticode signature is accepted.</summary>
/// <param name="SubjectCommonName">The common name of the signing certificate.</param>
/// <param name="IssuerThumbprintSha256">The SHA-256 thumbprint of the issuing certificate authority.</param>
public sealed record PinnedPublisher(string SubjectCommonName, string IssuerThumbprintSha256);
