// <copyright file="RootKeys.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Storage;

using System.Text.Json;
using MuDynasty.Launcher.Core.Security;

/// <summary>The public root keys: a JSON object of key ids and base64 public keys.</summary>
internal static class RootKeys
{
    /// <summary>The roots file used when none is named.</summary>
    public const string DefaultPath = "Launcher/publish/roots.json";

    /// <summary>Loads the roots from a file, or those compiled into the launcher.</summary>
    /// <param name="environment">The environment.</param>
    /// <param name="path">The file named on the command line, or null.</param>
    /// <returns>The roots.</returns>
    public static TrustedKeyRing Load(PublisherEnvironment environment, string? path)
    {
        var file = environment.Resolve(path ?? DefaultPath);
        if (path is null && !File.Exists(file))
        {
            return environment.DefaultRoots.Keys.Count > 0
                ? environment.DefaultRoots
                : throw PublisherException.Usage($"No root keys: create {DefaultPath} or pass --roots.");
        }

        try
        {
            var entries = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllBytes(file));
            if (entries is not { Count: > 0 })
            {
                throw PublisherException.Usage($"The roots file lists no key: {file}");
            }

            foreach (var (id, key) in entries)
            {
                SetupMarkers.Refuse(key, $"The key '{id}' of {file}");
            }

            return new TrustedKeyRing(entries.Select(entry => new TrustedKey(entry.Key, Convert.FromBase64String(entry.Value))));
        }
        catch (Exception exception) when (exception is IOException or JsonException or FormatException or ArgumentException)
        {
            throw PublisherException.Usage($"The roots file cannot be read: {exception.Message}");
        }
    }
}
