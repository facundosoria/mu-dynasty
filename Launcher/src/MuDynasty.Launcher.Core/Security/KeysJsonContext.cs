// <copyright file="KeysJsonContext.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

using System.Text.Json.Serialization;

/// <summary>The source generated serializer of the keys payload.</summary>
[JsonSourceGenerationOptions(
    AllowDuplicateProperties = false,
    PropertyNameCaseInsensitive = false,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    NumberHandling = JsonNumberHandling.Strict,
    RespectNullableAnnotations = true)]
[JsonSerializable(typeof(KeysDocumentJson.Root))]
internal sealed partial class KeysJsonContext : JsonSerializerContext;
