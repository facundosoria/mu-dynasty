// <copyright file="IniDocument.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Launch;

/// <summary>
/// An INI file which is changed value by value: line ends, comments and sections stay. It is written so that the
/// profile functions of Windows, which the game uses, read the values which were set.
/// </summary>
/// <remarks>
/// <para>
/// A file which was edited to deceive can be read differently by those functions and by this class. So everything
/// which could make them differ is removed when the file is read: byte order marks, control characters other than
/// the tab, and lines which open a section without closing it. The file is written in the code page of Windows,
/// without a byte order mark.
/// </para>
/// <para>
/// Names are compared without case and surrounding spaces. A value is read from the first section and the first key
/// of a name, as Windows does, and written to every one of them.
/// </para>
/// </remarks>
internal sealed class IniDocument
{
    private const string DefaultNewLine = "\r\n";

    // The byte order marks as characters: those of UTF-8 and UTF-16 as their bytes read in Latin-1, and the one
    // which a decoded file may still hold.
    private static readonly string[] MarkTexts = ["ï»¿", "ÿþ", "þÿ", "﻿"];

    private static readonly byte[] Utf16LittleMark = [0xFF, 0xFE];
    private static readonly byte[] Utf16BigMark = [0xFE, 0xFF];
    private static readonly char[] Blanks = [' ', '\t'];

    // Without a byte order mark the file is in the code page of Windows. Latin-1 maps every byte to one character
    // and back, so that whatever the player wrote is written back as it was.
    private static readonly Encoding FileEncoding = Encoding.Latin1;

    private readonly List<Line> _lines;
    private readonly string _newLine;

    private IniDocument(List<Line> lines)
    {
        this._lines = lines;
        this._newLine = lines.Select(line => line.End).FirstOrDefault(end => end.Length > 0) ?? DefaultNewLine;
    }

    /// <summary>Reads a file.</summary>
    /// <param name="bytes">The content of the file, in UTF-16 with a byte order mark or in single bytes.</param>
    /// <returns>The document.</returns>
    public static IniDocument Parse(ReadOnlySpan<byte> bytes)
    {
        var encoding = FileEncoding;
        if (bytes.StartsWith(Utf16LittleMark))
        {
            encoding = Encoding.Unicode;
            bytes = bytes[Utf16LittleMark.Length..];
        }
        else if (bytes.StartsWith(Utf16BigMark))
        {
            encoding = Encoding.BigEndianUnicode;
            bytes = bytes[Utf16BigMark.Length..];
        }

        var lines = Split(encoding.GetString(bytes))
            .Select(line => line with { Text = Clean(line.Text) })
            .Where(line => !IsUnclosedSection(line.Text))
            .ToList();
        return new IniDocument(lines);
    }

    /// <summary>Gets a value, without surrounding spaces and quotes.</summary>
    /// <param name="section">The section.</param>
    /// <param name="key">The key.</param>
    /// <returns>The value, or <see langword="null"/> if the key is missing.</returns>
    public string? Get(string section, string key)
    {
        var header = this._lines.FindIndex(line => IsSection(line.Text, section));
        if (header < 0 || this.FindKeys(header, key) is not [var position, ..])
        {
            return null;
        }

        var text = this._lines[position].Text;
        var value = text[(text.IndexOf('=', StringComparison.Ordinal) + 1)..].Trim(Blanks);
        return value.Length >= 2 && value[0] is '"' or '\'' && value[^1] == value[0] ? value[1..^1] : value;
    }

    /// <summary>
    /// Changes a value in every section and key of the name, adding the key and the section if they are missing.
    /// </summary>
    /// <param name="section">The section.</param>
    /// <param name="key">The key.</param>
    /// <param name="value">The value, in one line.</param>
    /// <exception cref="ArgumentException">When the value cannot be stored in one line of this file.</exception>
    public void Set(string section, string key, string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Any(char.IsControl) || FileEncoding.GetString(FileEncoding.GetBytes(value)) != value)
        {
            throw new ArgumentException($"The value of '{key}' cannot be written to the file.", nameof(value));
        }

        var headers = Enumerable.Range(0, this._lines.Count)
            .Where(position => IsSection(this._lines[position].Text, section))
            .ToList();
        if (headers.Count == 0)
        {
            this.Insert(this._lines.Count, $"[{section}]");
            this.Insert(this._lines.Count, $"{key}={value}");
            return;
        }

        // From the last one, so that an added line moves none of those which are still to change.
        foreach (var header in Enumerable.Reverse(headers))
        {
            var positions = this.FindKeys(header, key);
            if (positions.Count == 0)
            {
                this.Insert(this.EndOfSection(header), $"{key}={value}");
            }

            foreach (var position in positions)
            {
                this.Replace(position, value);
            }
        }
    }

    /// <summary>Writes the document.</summary>
    /// <returns>The content of the file.</returns>
    public byte[] ToBytes() => FileEncoding.GetBytes(string.Concat(this._lines.Select(line => line.Text + line.End)));

    private static List<Line> Split(string text)
    {
        var lines = new List<Line>();
        var start = 0;
        while (start < text.Length)
        {
            var end = text.AsSpan(start).IndexOfAny('\r', '\n');
            if (end < 0)
            {
                lines.Add(new Line(text[start..], string.Empty));
                break;
            }

            end += start;
            var length = text[end] == '\r' && end + 1 < text.Length && text[end + 1] == '\n' ? 2 : 1;
            lines.Add(new Line(text[start..end], text.Substring(end, length)));
            start = end + length;
        }

        return lines;
    }

    // Windows takes control characters for spaces or ends in some places, and removing them from text without a
    // mark also keeps Windows from taking the file for UTF-16.
    private static string Clean(string text)
    {
        var clean = string.Concat(text.Where(character => character >= ' ' || character == '\t'));
        int length;
        do
        {
            // Removing a mark can join the two halves of another one.
            length = clean.Length;
            clean = MarkTexts.Aggregate(clean, (rest, mark) => rest.Replace(mark, string.Empty, StringComparison.Ordinal));
        }
        while (clean.Length < length);

        return clean;
    }

    // Windows reads "[name" as the section "name", so such a line must not stay.
    private static bool IsUnclosedSection(string text)
        => text.AsSpan().TrimStart(Blanks).StartsWith('[') && SectionName(text) is null;

    private static string? SectionName(string text)
    {
        var trimmed = text.AsSpan().Trim(Blanks);
        var close = trimmed.IndexOf(']');
        return trimmed.Length > 0 && trimmed[0] == '[' && close > 0 ? trimmed[1..close].Trim(Blanks).ToString() : null;
    }

    private static bool IsSection(string text, string section)
        => string.Equals(SectionName(text), section, StringComparison.OrdinalIgnoreCase);

    private static bool IsEntry(string text)
    {
        var trimmed = text.AsSpan().TrimStart(Blanks);
        return trimmed.Length > 0 && trimmed[0] != ';';
    }

    // The positions of the keys of a name in the section which starts at the header.
    private List<int> FindKeys(int header, string key)
    {
        var positions = new List<int>();
        for (var position = header + 1; position < this._lines.Count; position++)
        {
            var text = this._lines[position].Text;
            if (SectionName(text) is not null)
            {
                break;
            }

            var equals = text.IndexOf('=', StringComparison.Ordinal);
            if (equals > 0 && IsEntry(text) && text.AsSpan(0, equals).Trim(Blanks).Equals(key, StringComparison.OrdinalIgnoreCase))
            {
                positions.Add(position);
            }
        }

        return positions;
    }

    // After the last entry, so that the comments and blank lines before the next section stay with it.
    private int EndOfSection(int header)
    {
        var end = header + 1;
        for (var position = header + 1; position < this._lines.Count; position++)
        {
            var text = this._lines[position].Text;
            if (SectionName(text) is not null)
            {
                break;
            }

            if (IsEntry(text))
            {
                end = position + 1;
            }
        }

        return end;
    }

    // The name and the spaces around the equals sign stay as the player wrote them.
    private void Replace(int position, string value)
    {
        var text = this._lines[position].Text;
        var start = text.IndexOf('=', StringComparison.Ordinal) + 1;
        while (start < text.Length && text[start] is ' ' or '\t')
        {
            start++;
        }

        this._lines[position] = this._lines[position] with { Text = text[..start] + value };
    }

    private void Insert(int position, string text)
    {
        if (position > 0 && this._lines[position - 1].End.Length == 0)
        {
            this._lines[position - 1] = this._lines[position - 1] with { End = this._newLine };
        }

        this._lines.Insert(position, new Line(text, this._newLine));
    }

    private readonly record struct Line(string Text, string End);
}
