// <copyright file="SpanishFormat.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

using MuDynasty.Launcher.App.Resources;

/// <summary>Numbers, sizes and times as the player reads them in Spanish, e.g. "12,4 MB/s" and "9 812".</summary>
public static class SpanishFormat
{
    private const double Kibibyte = 1024;
    private const double Mebibyte = Kibibyte * 1024;
    private const double Gibibyte = Mebibyte * 1024;
    private const int SecondsPerMinute = 60;
    private const int MinutesPerHour = 60;

    // A no-break space groups the thousands, so that a number never wraps.
    private static readonly NumberFormatInfo Numbers = NumberFormatInfo.ReadOnly(new NumberFormatInfo
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = "\u00A0",
        NumberGroupSizes = [3],
    });

    /// <summary>Formats a whole number.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The text.</returns>
    public static string Count(long value) => value.ToString("N0", Numbers);

    /// <summary>Formats a size: gigabytes with one decimal, smaller units without decimals.</summary>
    /// <param name="bytes">The size in bytes.</param>
    /// <returns>The text.</returns>
    public static string Size(long bytes) => bytes switch
    {
        >= (long)Gibibyte => Fill(Strings.Gigabytes, (bytes / Gibibyte).ToString("0.#", Numbers)),
        >= (long)Mebibyte => Fill(Strings.Megabytes, (bytes / Mebibyte).ToString("N0", Numbers)),
        _ => Fill(Strings.Kilobytes, (Math.Max(0, bytes) / Kibibyte).ToString("N0", Numbers)),
    };

    /// <summary>Formats a download speed.</summary>
    /// <param name="bytesPerSecond">The speed.</param>
    /// <returns>The text.</returns>
    public static string Speed(double bytesPerSecond)
    {
        var amount = bytesPerSecond >= Mebibyte
            ? Fill(Strings.Megabytes, (bytesPerSecond / Mebibyte).ToString("0.0", Numbers))
            : Fill(Strings.Kilobytes, (Math.Max(0, bytesPerSecond) / Kibibyte).ToString("N0", Numbers));
        return Fill(Strings.PerSecond, amount);
    }

    /// <summary>Formats a remaining time, rounded up so that it never reads zero.</summary>
    /// <param name="time">The time.</param>
    /// <returns>The text.</returns>
    public static string Duration(TimeSpan time)
    {
        var seconds = (long)Math.Ceiling(Math.Max(1, time.TotalSeconds));
        if (seconds < SecondsPerMinute)
        {
            return Fill(Strings.Seconds, Count(seconds));
        }

        var minutes = (seconds + SecondsPerMinute - 1) / SecondsPerMinute;
        return minutes < MinutesPerHour
            ? Fill(Strings.Minutes, Count(minutes))
            : Fill(Strings.HoursMinutes, Count(minutes / MinutesPerHour), Count(minutes % MinutesPerHour));
    }

    /// <summary>Fills the placeholders of a text.</summary>
    /// <param name="format">The text with placeholders.</param>
    /// <param name="arguments">The values.</param>
    /// <returns>The filled text.</returns>
    public static string Fill(string format, params object[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, format, arguments);
}
