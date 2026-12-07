// <copyright file="ConfigTemplate.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Building;

/// <summary>Sets <c>[Client] Name</c> of <c>config.ini.template</c>, which fixes the user folder of the client.</summary>
internal static class ConfigTemplate
{
    /// <summary>The file name of the template.</summary>
    public const string FileName = "config.ini.template";

    private const string Section = "[Client]";
    private const string Key = "Name";

    /// <summary>Returns the template with the name set. Every other byte stays as it was.</summary>
    /// <param name="template">The template.</param>
    /// <param name="name">The name of the user folder.</param>
    /// <returns>The new template.</returns>
    public static byte[] SetClientName(ReadOnlySpan<byte> template, string name)
    {
        if (template.Length >= 2 && ((template[0] == 0xFF && template[1] == 0xFE) || (template[0] == 0xFE && template[1] == 0xFF)))
        {
            throw PublisherException.Rejected($"{FileName} is UTF-16; only single byte encodings are supported.");
        }

        // Latin-1 maps every byte to one character and back, so unchanged text keeps its bytes.
        var text = Encoding.Latin1.GetString(template);
        var newLine = text.Contains("\r\n", StringComparison.Ordinal) || !text.Contains('\n', StringComparison.Ordinal) ? "\r\n" : "\n";
        var byteOrderMark = text.StartsWith("ï»¿", StringComparison.Ordinal) ? 3 : 0;
        var inSection = false;
        var afterHeader = -1;
        for (var start = byteOrderMark; start < text.Length;)
        {
            var feed = text.IndexOf('\n', start);
            var next = feed < 0 ? text.Length : feed + 1;
            var line = text[start..next].TrimEnd('\r', '\n');
            var trimmed = line.Trim();
            if (trimmed.StartsWith('['))
            {
                inSection = trimmed.Equals(Section, StringComparison.OrdinalIgnoreCase);
                if (inSection && afterHeader < 0)
                {
                    afterHeader = next;
                }
            }
            else if (inSection)
            {
                var equals = line.IndexOf('=', StringComparison.Ordinal);
                if (equals >= 0 && line[..equals].Trim().Equals(Key, StringComparison.OrdinalIgnoreCase))
                {
                    return Encoding.Latin1.GetBytes(string.Concat(text.AsSpan(0, start + equals + 1), name, text.AsSpan(start + line.Length)));
                }
            }

            start = next;
        }

        if (afterHeader >= 0)
        {
            var separator = text[afterHeader - 1] == '\n' ? string.Empty : newLine;
            return Encoding.Latin1.GetBytes(text.Insert(afterHeader, $"{separator}{Key}={name}{newLine}"));
        }

        var gap = text.Length == byteOrderMark || text.EndsWith('\n') ? string.Empty : newLine;
        return Encoding.Latin1.GetBytes($"{text}{gap}{Section}{newLine}{Key}={name}{newLine}");
    }
}
