// <copyright file="ReleaseLog.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Releases;

using System.Text.Json;
using MuDynasty.Launcher.Core.Manifest;

/// <summary>
/// The public register of everything which was signed: one JSON line per document, each naming the hash
/// of the line before it. It is committed to the repository.
/// </summary>
internal sealed class ReleaseLog
{
    /// <summary>The folder used when none is named.</summary>
    public const string DefaultFolder = "Launcher/publish/releases";

    private static readonly string FirstPrevious = new('0', Sha256Hash.Length * 2);

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    private readonly string _path;

    private ReleaseLog(string path)
    {
        this._path = path;
    }

    /// <summary>The register of a channel.</summary>
    /// <param name="folder">The folder of the registers.</param>
    /// <param name="channel">The channel.</param>
    /// <returns>The register.</returns>
    public static ReleaseLog ForChannel(string folder, ManifestChannel channel)
        => new(Path.Combine(folder, Channels.Name(channel) + ".log"));

    /// <summary>The register of the keys documents.</summary>
    /// <param name="folder">The folder of the registers.</param>
    /// <returns>The register.</returns>
    public static ReleaseLog ForKeys(string folder) => new(Path.Combine(folder, "keys.log"));

    /// <summary>Reads the register and checks its chain.</summary>
    /// <returns>The entries, oldest first.</returns>
    public IReadOnlyList<ReleaseEntry> Read()
    {
        if (!File.Exists(this._path))
        {
            return [];
        }

        var entries = new List<ReleaseEntry>();
        var previous = FirstPrevious;
        foreach (var line in File.ReadAllLines(this._path, Encoding.UTF8))
        {
            ReleaseEntry? entry;
            try
            {
                entry = JsonSerializer.Deserialize<ReleaseEntry>(line, Options);
            }
            catch (JsonException)
            {
                entry = null;
            }

            if (entry is null || entry.Previous != previous)
            {
                throw PublisherException.Signature($"The release register is broken at line {entries.Count + 1}: {this._path}");
            }

            entries.Add(entry);
            previous = HashLine(line);
        }

        return entries;
    }

    /// <summary>Adds an entry at the end. Its link to the previous line is filled in here.</summary>
    /// <param name="entry">The entry.</param>
    public void Append(ReleaseEntry entry)
    {
        this.Read();
        var last = File.Exists(this._path) ? File.ReadAllLines(this._path, Encoding.UTF8).LastOrDefault() : null;
        var line = JsonSerializer.Serialize(entry with { Previous = last is null ? FirstPrevious : HashLine(last) }, Options);
        Directory.CreateDirectory(Path.GetDirectoryName(this._path)!);
        File.AppendAllText(this._path, line + "\r\n");
    }

    private static string HashLine(string line) => Hashes.Of(Encoding.UTF8.GetBytes(line)).ToString();
}
