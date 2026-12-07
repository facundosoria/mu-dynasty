// <copyright file="TestClock.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

/// <summary>The fixed time of the test documents and vectors.</summary>
public static class TestClock
{
    /// <summary>Gets 2026-12-01T00:00:00Z.</summary>
    public static DateTimeOffset Now { get; } = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Gets the clock skew tolerance of the launcher.</summary>
    public static TimeSpan Tolerance { get; } = TimeSpan.FromHours(24);

    /// <summary>Formats a time like the signed documents do.</summary>
    /// <param name="time">The time.</param>
    /// <returns>The text.</returns>
    public static string Format(DateTimeOffset time)
        => time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
