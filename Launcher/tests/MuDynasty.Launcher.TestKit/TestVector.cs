// <copyright file="TestVector.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

/// <summary>One entry of contracts/vectors/vectors.json.</summary>
/// <param name="File">The file, relative to the vectors folder.</param>
/// <param name="Type">"manifest" or "keys".</param>
/// <param name="Expected">"valid" or the name of the rejection reason.</param>
/// <param name="KeyId">The signer which a valid vector reports: the client key, or the root key.</param>
/// <param name="Minimum">The minimum sequence of a manifest, or the minimum version of a keys document.</param>
public sealed record TestVector(string File, string Type, string Expected, string? KeyId, long Minimum);
