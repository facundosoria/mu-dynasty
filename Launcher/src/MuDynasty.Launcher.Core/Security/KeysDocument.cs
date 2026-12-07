// <copyright file="KeysDocument.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>The list of publishing keys, signed by a root key.</summary>
/// <param name="Schema">The major version of the contract.</param>
/// <param name="Product">The product name.</param>
/// <param name="Version">A number which only grows with every new document.</param>
/// <param name="PublishedAt">When the document was published.</param>
/// <param name="ExpiresAt">When the document stops being valid.</param>
/// <param name="Keys">The active publishing keys.</param>
/// <param name="Revoked">The ids of the revoked keys.</param>
/// <param name="MinimumManifestSequence">The lowest accepted manifest sequence per channel.</param>
public sealed record KeysDocument(
    int Schema,
    string Product,
    long Version,
    DateTimeOffset PublishedAt,
    DateTimeOffset ExpiresAt,
    IReadOnlyList<PublishingKey> Keys,
    IReadOnlySet<string> Revoked,
    IReadOnlyDictionary<ManifestChannel, long> MinimumManifestSequence);
