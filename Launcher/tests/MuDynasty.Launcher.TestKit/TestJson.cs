// <copyright file="TestJson.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

/// <summary>Writes test documents with a stable layout.</summary>
public static class TestJson
{
    /// <summary>Serializes a node with an indentation of two spaces and a final line end.</summary>
    /// <param name="node">The node.</param>
    /// <param name="newLine">The line end.</param>
    /// <returns>UTF-8 bytes without a byte order mark.</returns>
    public static byte[] Serialize(JsonNode node, string newLine)
    {
        ArgumentNullException.ThrowIfNull(node);
        var options = new JsonWriterOptions
        {
            Indented = true,
            IndentSize = 2,
            NewLine = newLine,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, options))
        {
            node.WriteTo(writer);
        }

        stream.Write(Encoding.UTF8.GetBytes(newLine));
        return stream.ToArray();
    }
}
