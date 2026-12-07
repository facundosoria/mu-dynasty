// <copyright file="ManifestAssembler.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Building;

using System.Text.Encodings.Web;
using System.Text.Json;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Publisher.Objects;

/// <summary>Writes the payload of a manifest.</summary>
internal static class ManifestAssembler
{
    /// <summary>The format of the times in the documents.</summary>
    public const string TimeFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    private static readonly JsonSerializerOptions IntegrityOptions = new(JsonSerializerDefaults.Web);

    /// <summary>A time as the documents write it.</summary>
    /// <param name="time">The time.</param>
    /// <returns>The text.</returns>
    public static string Format(DateTimeOffset time) => time.UtcDateTime.ToString(TimeFormat, CultureInfo.InvariantCulture);

    /// <summary>Builds the payload. It is written without indentation to stay within the size limit of launchers.</summary>
    /// <param name="settings">The settings.</param>
    /// <param name="packed">The files and packs.</param>
    /// <returns>The UTF-8 bytes which are signed.</returns>
    public static byte[] Build(ManifestSettings settings, PackResult packed)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            writer.WriteStartObject();
            writer.WriteNumber("schema", 1);
            writer.WriteString("product", "mu-dynasty-client");
            writer.WriteString("channel", Channels.Name(settings.Channel));
            writer.WriteString("version", settings.Version);
            writer.WriteNumber("sequence", settings.Sequence);
            writer.WriteString("publishedAt", Format(settings.PublishedAt));
            writer.WriteString("expiresAt", Format(settings.ExpiresAt));
            writer.WriteString("minLauncherVersion", settings.MinLauncherVersion);

            writer.WriteStartObject("server");
            writer.WriteString("host", settings.Server.Host);
            writer.WriteNumber("port", settings.Server.Port);
            writer.WriteEndObject();

            writer.WriteStartObject("client");
            writer.WriteString("entry", settings.Entry);
            writer.WriteString("userFolderName", settings.UserFolderName);
            if (settings.ProtocolVersion is not null)
            {
                writer.WriteString("protocolVersion", settings.ProtocolVersion);
            }

            writer.WriteEndObject();

            writer.WriteStartArray("baseUrls");
            foreach (var url in settings.BaseUrls)
            {
                writer.WriteStringValue(url);
            }

            writer.WriteEndArray();
            WritePacks(writer, packed);
            WriteFiles(writer, packed);
            writer.WritePropertyName("integrity");
            JsonSerializer.Serialize(writer, settings.Integrity, IntegrityOptions);
            WriteReleases(writer, settings);
            writer.WriteEndObject();
        }

        return stream.ToArray();
    }

    private static void WritePacks(Utf8JsonWriter writer, PackResult packed)
    {
        writer.WriteStartArray("packs");
        foreach (var pack in packed.Packs)
        {
            writer.WriteStartObject();
            writer.WriteString("sha256", pack.Sha256.ToString());
            writer.WriteNumber("size", pack.Size);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static void WriteFiles(Utf8JsonWriter writer, PackResult packed)
    {
        writer.WriteStartArray("files");
        foreach (var (file, stored) in packed.Files)
        {
            writer.WriteStartObject();
            writer.WriteString("path", file.Path.Value);
            writer.WriteNumber("size", file.Size);
            writer.WriteString("sha256", file.Sha256.ToString());
            writer.WriteString("kind", file.Kind.ToString().ToLowerInvariant());
            writer.WriteStartObject("object");
            writer.WriteString("pack", stored.Pack.ToString());
            writer.WriteNumber("offset", stored.Offset);
            writer.WriteNumber("packedSize", stored.PackedSize);
            writer.WriteString("packedSha256", stored.PackedSha256.ToString());
            writer.WriteString("encoding", stored.Encoding == ObjectEncoding.Zstd ? "zstd" : "identity");
            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static void WriteReleases(Utf8JsonWriter writer, ManifestSettings settings)
    {
        if (settings.FullPackage is { } package)
        {
            writer.WriteStartObject("fullPackage");
            writer.WriteString("url", package.Url.OriginalString);
            writer.WriteNumber("size", package.Size);
            writer.WriteString("sha256", package.Sha256.ToString());
            writer.WriteEndObject();
        }

        if (settings.Launcher is { } launcher)
        {
            writer.WriteStartObject("launcher");
            writer.WriteString("version", launcher.Version);
            writer.WriteString("feed", launcher.Feed.OriginalString);
            writer.WriteString("packageSha256", launcher.PackageSha256.ToString());
            writer.WriteEndObject();
        }
    }
}
