// <copyright file="PathGlob.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>A glob over relative paths: '/', case-insensitive, '*' within a segment, '**' any number of segments, '?' one char.</summary>
public sealed class PathGlob
{
    private const string AnySegments = "**";

    private readonly string[] _segments;

    private PathGlob(string pattern, string[] segments)
    {
        this.Pattern = pattern;
        this._segments = segments;
    }

    /// <summary>Gets the pattern as written.</summary>
    public string Pattern { get; }

    /// <summary>Parses a glob.</summary>
    /// <param name="pattern">The pattern, with '/' separators.</param>
    /// <returns>The glob.</returns>
    /// <exception cref="FormatException">
    /// When the pattern is empty, starts with '/', contains a backslash or an empty segment,
    /// or uses "**" as anything else than a whole segment.
    /// </exception>
    public static PathGlob Parse(string pattern)
    {
        if (string.IsNullOrEmpty(pattern))
        {
            throw new FormatException("A glob must not be empty.");
        }

        if (pattern.Contains('\\', StringComparison.Ordinal))
        {
            throw new FormatException($"A glob uses '/' as separator: '{pattern}'.");
        }

        var segments = pattern.Split('/');
        foreach (var segment in segments)
        {
            if (segment.Length == 0)
            {
                throw new FormatException($"A glob must be relative and without empty segments: '{pattern}'.");
            }

            if (segment != AnySegments && segment.Contains(AnySegments, StringComparison.Ordinal))
            {
                throw new FormatException($"'**' must be a whole segment: '{pattern}'.");
            }
        }

        return new PathGlob(pattern, segments);
    }

    /// <summary>Checks whether a path matches the glob.</summary>
    /// <param name="relativePath">A relative path which uses '/' or '\'.</param>
    /// <returns><see langword="true"/> if it matches.</returns>
    public bool IsMatch(string relativePath)
    {
        ArgumentNullException.ThrowIfNull(relativePath);
        var path = relativePath.Replace('\\', '/').Split('/');

        // matches[j] tells whether the pattern segments seen so far match the first j path segments.
        var matches = new bool[path.Length + 1];
        matches[0] = true;
        foreach (var segment in this._segments)
        {
            if (segment == AnySegments)
            {
                for (var j = 1; j <= path.Length; j++)
                {
                    matches[j] |= matches[j - 1];
                }
            }
            else
            {
                for (var j = path.Length; j > 0; j--)
                {
                    matches[j] = matches[j - 1] && IsSegmentMatch(segment, path[j - 1]);
                }

                matches[0] = false;
            }
        }

        return matches[path.Length];
    }

    /// <inheritdoc />
    public override string ToString() => this.Pattern;

    private static bool IsSegmentMatch(string pattern, string text)
    {
        var p = 0;
        var t = 0;
        var star = -1;
        var resume = 0;
        while (t < text.Length)
        {
            if (p < pattern.Length && pattern[p] == '*')
            {
                star = p++;
                resume = t;
            }
            else if (p < pattern.Length && (pattern[p] == '?' || char.ToUpperInvariant(pattern[p]) == char.ToUpperInvariant(text[t])))
            {
                p++;
                t++;
            }
            else if (star >= 0)
            {
                p = star + 1;
                t = ++resume;
            }
            else
            {
                return false;
            }
        }

        while (p < pattern.Length && pattern[p] == '*')
        {
            p++;
        }

        return p == pattern.Length;
    }
}
