// <copyright file="UtcTimestamp.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>The date format of the signed documents.</summary>
internal static class UtcTimestamp
{
    private const string Format = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    /// <summary>Tries to parse a date like 2026-12-01T00:00:00Z.</summary>
    /// <param name="text">The text.</param>
    /// <param name="value">The date.</param>
    /// <returns><see langword="true"/> if the text has exactly that form.</returns>
    public static bool TryParse(string? text, out DateTimeOffset value)
        => DateTimeOffset.TryParseExact(
            text,
            Format,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out value);
}
