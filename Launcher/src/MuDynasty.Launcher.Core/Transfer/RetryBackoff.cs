// <copyright file="RetryBackoff.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

/// <summary>The exponential waiting time between attempts, with random variation.</summary>
internal static class RetryBackoff
{
    private const double MinimumShare = 0.5;

    private static readonly TimeSpan First = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(8);

    /// <summary>Gets the time to wait.</summary>
    /// <param name="failures">How many attempts failed before the last one.</param>
    /// <param name="random">A number from 0 to 1 which varies the time.</param>
    /// <returns>Between half and all of 250 ms × 2^failures, at most 8 seconds.</returns>
    public static TimeSpan GetDelay(int failures, double random)
    {
        var full = Math.Min(First.TotalMilliseconds * Math.Pow(2, failures), Longest.TotalMilliseconds);
        return TimeSpan.FromMilliseconds(full * (MinimumShare + ((1 - MinimumShare) * random)));
    }
}
