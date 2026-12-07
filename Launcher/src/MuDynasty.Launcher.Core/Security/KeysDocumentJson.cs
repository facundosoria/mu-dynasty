// <copyright file="KeysDocumentJson.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

// The members mirror the properties of the JSON contract, see Launcher/contracts.
#pragma warning disable SA1600

/// <summary>The JSON shape of a keys payload. Unknown properties are ignored.</summary>
internal static class KeysDocumentJson
{
    internal sealed class Root
    {
        public required long Version { get; init; }

        public required string PublishedAt { get; init; }

        public required string ExpiresAt { get; init; }

        public required List<Key> Keys { get; init; }

        public required List<string> Revoked { get; init; }

        public required Dictionary<string, long> MinimumManifestSequence { get; init; }
    }

    internal sealed class Key
    {
        public required string KeyId { get; init; }

        public required string PublicKey { get; init; }

        public required List<string> Channels { get; init; }

        public required List<string> Roles { get; init; }

        public required string NotAfter { get; init; }
    }
}
