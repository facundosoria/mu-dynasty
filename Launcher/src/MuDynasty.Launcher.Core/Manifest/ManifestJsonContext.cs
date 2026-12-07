// <copyright file="ManifestJsonContext.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

using System.Text.Json.Serialization;

/// <summary>The source generated serializer of the manifest payload.</summary>
[JsonSourceGenerationOptions(
    AllowDuplicateProperties = false,
    PropertyNameCaseInsensitive = false,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    NumberHandling = JsonNumberHandling.Strict,
    RespectNullableAnnotations = true)]
[JsonSerializable(typeof(ManifestDocument.Root))]
internal sealed partial class ManifestJsonContext : JsonSerializerContext;
