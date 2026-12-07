// <copyright file="StorageJsonContext.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

using System.Text.Json.Serialization;

/// <summary>The serialization of the state files.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(LocalIndexDocument))]
[JsonSerializable(typeof(LauncherState))]
internal sealed partial class StorageJsonContext : JsonSerializerContext;
