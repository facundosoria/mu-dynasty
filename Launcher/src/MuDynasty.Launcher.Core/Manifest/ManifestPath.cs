// <copyright file="ManifestPath.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

using System.Buffers;
using System.Globalization;

/// <summary>A validated, relative path inside the game folder, with '/' separators.</summary>
/// <remarks>Comparisons are ordinal and case-insensitive (Windows semantics).</remarks>
public readonly record struct ManifestPath
{
    private const int MaxLength = 240;

    private static readonly SearchValues<char> ForbiddenCharacters = SearchValues.Create("<>:\"|?*");

    // Letters and marks which show nothing: the Hangul fillers and the combining grapheme joiner.
    private static readonly SearchValues<char> InvisibleCharacters = SearchValues.Create("\u115F\u1160\u3164\uFFA0\u034F");

    private static readonly HashSet<string> ReservedNames = CreateReservedNames();

    private readonly string? _value;

    private ManifestPath(string value)
    {
        this._value = value;
    }

    /// <summary>Gets the path with '/' separators; empty for the default value.</summary>
    public string Value => this._value ?? string.Empty;

    /// <summary>Tries to create a path.</summary>
    /// <param name="value">The relative path.</param>
    /// <param name="path">The path, if it is valid.</param>
    /// <param name="rejection">The reason of a rejection, or <see cref="PathRejection.None"/>.</param>
    /// <returns><see langword="true"/> if the path is valid.</returns>
    public static bool TryCreate(string? value, out ManifestPath path, out PathRejection rejection)
    {
        rejection = Validate(value);
        path = rejection == PathRejection.None ? new ManifestPath(value!) : default;
        return rejection == PathRejection.None;
    }

    /// <summary>Creates a path.</summary>
    /// <param name="value">The relative path.</param>
    /// <returns>The path.</returns>
    /// <exception cref="ArgumentException">When the path is rejected.</exception>
    public static ManifestPath Create(string value)
    {
        return TryCreate(value, out var path, out var rejection)
            ? path
            : throw new ArgumentException($"Invalid manifest path ({rejection}): '{value}'.", nameof(value));
    }

    /// <summary>The full path below <paramref name="root"/>; throws if it would escape the root.</summary>
    /// <param name="root">The folder which contains the file.</param>
    /// <returns>The full path.</returns>
    /// <exception cref="InvalidOperationException">When the path is the default value or would escape the root.</exception>
    public string ToFullPath(string root)
    {
        ArgumentException.ThrowIfNullOrEmpty(root);
        if (this._value is null)
        {
            throw new InvalidOperationException("The default manifest path does not name a file.");
        }

        var fullRoot = Path.GetFullPath(root);
        if (!Path.EndsInDirectorySeparator(fullRoot))
        {
            fullRoot += Path.DirectorySeparatorChar;
        }

        var fullPath = Path.GetFullPath(Path.Combine(fullRoot, this._value.Replace('/', Path.DirectorySeparatorChar)));
        return fullPath.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase)
            ? fullPath
            : throw new InvalidOperationException($"The path '{this._value}' escapes its root folder.");
    }

    /// <summary>Compares two paths without case.</summary>
    /// <param name="other">The other path.</param>
    /// <returns><see langword="true"/> if both name the same file.</returns>
    public bool Equals(ManifestPath other) => string.Equals(this.Value, other.Value, StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc />
    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(this.Value);

    /// <inheritdoc />
    public override string ToString() => this.Value;

    private static PathRejection Validate(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return PathRejection.Empty;
        }

        if (value.Length > MaxLength)
        {
            return PathRejection.TooLong;
        }

        if (value[0] == '/'
            || value.StartsWith(@"\\", StringComparison.Ordinal)
            || (value.Length >= 2 && value[1] == ':' && char.IsAsciiLetter(value[0])))
        {
            return PathRejection.Absolute;
        }

        if (value.Contains('\\', StringComparison.Ordinal))
        {
            return PathRejection.Backslash;
        }

        foreach (var segment in value.Split('/'))
        {
            var rejection = ValidateSegment(segment);
            if (rejection != PathRejection.None)
            {
                return rejection;
            }
        }

        return PathRejection.None;
    }

    private static PathRejection ValidateSegment(string segment)
    {
        if (segment.Length == 0)
        {
            return PathRejection.EmptySegment;
        }

        if (segment is "." or "..")
        {
            return PathRejection.DotSegment;
        }

        if (segment.AsSpan().ContainsAny(ForbiddenCharacters) || HasUnsafeCharacter(segment))
        {
            return PathRejection.InvalidCharacter;
        }

        // Windows treats "con", "con.txt" and "con .txt" as the console device.
        var dot = segment.IndexOf('.', StringComparison.Ordinal);
        var baseName = (dot < 0 ? segment : segment[..dot]).TrimEnd(' ');
        if (ReservedNames.Contains(baseName))
        {
            return PathRejection.ReservedName;
        }

        if (segment[^1] is '.' or ' ')
        {
            return PathRejection.TrailingDotOrSpace;
        }

        return LooksLikeShortName(segment) ? PathRejection.ShortNameAlias : PathRejection.None;
    }

    private static bool LooksLikeShortName(string segment)
    {
        for (var index = 1; index < segment.Length; index++)
        {
            if (segment[index - 1] == '~' && char.IsAsciiDigit(segment[index]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Looks for control and invisible characters, unusual spaces and separators, and unpaired surrogates.</summary>
    private static bool HasUnsafeCharacter(string segment)
    {
        var remaining = segment.AsSpan();
        while (!remaining.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(remaining, out var rune, out var consumed) != OperationStatus.Done || IsUnsafe(rune))
            {
                return true;
            }

            remaining = remaining[consumed..];
        }

        return false;
    }

    private static bool IsUnsafe(Rune rune)
        => Rune.GetUnicodeCategory(rune) switch
        {
            UnicodeCategory.Control or UnicodeCategory.Format => true,
            UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator => true,

            // The plain space is the only one which cannot be mistaken for another.
            UnicodeCategory.SpaceSeparator => rune.Value != ' ',
            _ => rune.IsBmp && InvisibleCharacters.Contains((char)rune.Value),
        };

    private static HashSet<string> CreateReservedNames()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$" };

        // Windows also reserves the superscript digits one, two and three after COM and LPT.
        foreach (var digit in "0123456789¹²³")
        {
            names.Add($"COM{digit}");
            names.Add($"LPT{digit}");
        }

        return names;
    }
}
