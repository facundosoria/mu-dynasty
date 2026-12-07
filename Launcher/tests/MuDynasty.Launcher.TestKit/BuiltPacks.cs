// <copyright file="BuiltPacks.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

using System.Text.Json.Nodes;

/// <summary>The packs and the file entries of a built manifest.</summary>
/// <param name="Packs">The pack bytes by their lowercase hash, in publication order.</param>
/// <param name="Files">The file entries of the manifest.</param>
public sealed record BuiltPacks(IReadOnlyList<KeyValuePair<string, byte[]>> Packs, IReadOnlyList<JsonObject> Files);
