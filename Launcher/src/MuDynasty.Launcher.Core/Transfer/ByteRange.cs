// <copyright file="ByteRange.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

/// <summary>A half-open range of bytes inside a pack.</summary>
/// <param name="Start">The first byte.</param>
/// <param name="End">The position after the last byte.</param>
internal readonly record struct ByteRange(long Start, long End)
{
    /// <summary>Ranges with a smaller gap between them are requested together.</summary>
    public const long MergeGap = 64 * 1024;

    /// <summary>Joins sorted, non-overlapping ranges whose gaps are small.</summary>
    /// <param name="ranges">The ranges, sorted by their start.</param>
    /// <returns>The joined ranges.</returns>
    public static IReadOnlyList<ByteRange> Merge(IEnumerable<ByteRange> ranges)
    {
        var merged = new List<ByteRange>();
        foreach (var range in ranges)
        {
            if (merged.Count > 0 && range.Start - merged[^1].End < MergeGap)
            {
                merged[^1] = merged[^1] with { End = Math.Max(merged[^1].End, range.End) };
            }
            else
            {
                merged.Add(range);
            }
        }

        return merged;
    }
}
