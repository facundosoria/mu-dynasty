// <copyright file="KeysInput.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Commands;

using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>The file <c>publish/keys-input.json</c>: the keys document without what the publisher fills in.</summary>
internal sealed class KeysInput
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
    };

    /// <summary>Gets the version, which grows with every change.</summary>
    public required long Version { get; init; }

    /// <summary>Gets the expiration of the document.</summary>
    public required string ExpiresAt { get; init; }

    /// <summary>Gets the publishing keys.</summary>
    public required IReadOnlyList<Key> Keys { get; init; }

    /// <summary>Gets the revoked key ids.</summary>
    public required IReadOnlyList<string> Revoked { get; init; }

    /// <summary>Gets the lowest accepted manifest sequence of each channel.</summary>
    public required IReadOnlyDictionary<string, long> MinimumManifestSequence { get; init; }

    /// <summary>Loads the file.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The input.</returns>
    public static KeysInput Load(string path)
    {
        try
        {
            var input = JsonSerializer.Deserialize<KeysInput>(File.ReadAllBytes(path), Options)
                ?? throw PublisherException.Usage($"The keys input is empty: {path}");
            foreach (var key in input.Keys)
            {
                SetupMarkers.Refuse(key.PublicKey, $"The key '{key.KeyId}' of {path}");
            }

            return input;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            throw PublisherException.Usage($"The keys input cannot be read: {exception.Message}");
        }
    }

    /// <summary>One publishing key.</summary>
    internal sealed class Key
    {
        /// <summary>Gets the id.</summary>
        public required string KeyId { get; init; }

        /// <summary>Gets the public key in base64.</summary>
        public required string PublicKey { get; init; }

        /// <summary>Gets the channels.</summary>
        public required IReadOnlyList<string> Channels { get; init; }

        /// <summary>Gets the roles.</summary>
        public required IReadOnlyList<string> Roles { get; init; }

        /// <summary>Gets the expiration of the key.</summary>
        public required string NotAfter { get; init; }
    }
}
