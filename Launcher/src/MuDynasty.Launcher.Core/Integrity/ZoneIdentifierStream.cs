// <copyright file="ZoneIdentifierStream.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

/// <summary>
/// Recognizes the "Mark of the Web", which Windows writes on a downloaded file and on everything extracted from
/// a downloaded archive. Only a small stream with the content of such a mark is one: it cannot hold a program,
/// because a program starts with "MZ", and it is too small to be used as a store.
/// </summary>
internal static class ZoneIdentifierStream
{
    /// <summary>The name of the stream.</summary>
    public const string Name = "Zone.Identifier";

    /// <summary>The largest accepted mark.</summary>
    public const int MaxBytes = 4 * 1024;

    private const char KeySeparator = '=';

    private static ReadOnlySpan<byte> Header => "[ZoneTransfer]"u8;

    private static ReadOnlySpan<byte> ZoneKey => "ZoneId="u8;

    /// <summary>Checks the content of a stream with the name of the mark.</summary>
    /// <param name="content">The whole content.</param>
    /// <returns>
    /// Whether it is the section header, followed by "key=value" lines of which one is a numeric ZoneId.
    /// </returns>
    public static bool IsValid(ReadOnlySpan<byte> content)
    {
        if (content.Length > MaxBytes || !content.StartsWith(Header))
        {
            return false;
        }

        var rest = content[Header.Length..];
        if (rest.IsEmpty || rest[0] is not ((byte)'\r' or (byte)'\n'))
        {
            return false;
        }

        var hasZone = false;
        while (!rest.IsEmpty)
        {
            var end = rest.IndexOfAny((byte)'\r', (byte)'\n');
            var line = end < 0 ? rest : rest[..end];
            rest = end < 0 ? [] : rest[(end + 1)..];
            if (line.IsEmpty)
            {
                continue;
            }

            if (!IsEntry(line))
            {
                return false;
            }

            if (line.StartsWith(ZoneKey))
            {
                var zone = line[ZoneKey.Length..];
                if (zone.IsEmpty || zone.ContainsAnyExceptInRange((byte)'0', (byte)'9'))
                {
                    return false;
                }

                hasZone = true;
            }
        }

        return hasZone;
    }

    /// <summary>Checks a stream of a file.</summary>
    /// <param name="streamPath">The extended path with the stream name.</param>
    /// <returns>Whether it holds a valid mark.</returns>
    /// <exception cref="IOException">When the stream cannot be read.</exception>
    public static bool IsValidFile(string streamPath)
    {
        // One byte more than allowed shows that a stream is too long, without reading the rest of it.
        Span<byte> buffer = stackalloc byte[MaxBytes + 1];
        using var stream = new FileStream(
            streamPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, bufferSize: 1);
        var read = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
        return IsValid(buffer[..read]);
    }

    // A key of letters and digits, then any value without control characters.
    private static bool IsEntry(ReadOnlySpan<byte> line)
    {
        var separator = line.IndexOf((byte)KeySeparator);
        if (separator <= 0)
        {
            return false;
        }

        foreach (var character in line[..separator])
        {
            if (!char.IsAsciiLetterOrDigit((char)character))
            {
                return false;
            }
        }

        return !line.ContainsAnyInRange((byte)0, (byte)0x1F);
    }
}
