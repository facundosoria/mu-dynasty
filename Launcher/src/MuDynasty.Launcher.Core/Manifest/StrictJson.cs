// <copyright file="StrictJson.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

using System.Text.Json;

/// <summary>Parses signed JSON documents.</summary>
internal static class StrictJson
{
    /// <summary>Parses a document and rejects duplicate properties at any depth.</summary>
    /// <param name="utf8">The UTF-8 bytes.</param>
    /// <returns>The document.</returns>
    /// <exception cref="JsonException">When the bytes are not such a document.</exception>
    public static JsonDocument Parse(ReadOnlyMemory<byte> utf8)
        => JsonDocument.Parse(utf8, new JsonDocumentOptions { AllowDuplicateProperties = false });
}
