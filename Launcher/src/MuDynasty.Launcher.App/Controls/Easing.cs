// <copyright file="Easing.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

/// <summary>The curves of the animations.</summary>
public static class Easing
{
    private const int Iterations = 24;

    /// <summary>The "out-soft" curve of the design, cubic-bezier(.2,.7,.3,1).</summary>
    /// <param name="progress">The progress, 0-1.</param>
    /// <returns>The eased progress.</returns>
    public static double OutSoft(double progress) => CubicBezier(0.2, 0.7, 0.3, 1, progress);

    /// <summary>The "in-out" curve of the design, cubic-bezier(.45,0,.55,1).</summary>
    /// <param name="progress">The progress, 0-1.</param>
    /// <returns>The eased progress.</returns>
    public static double InOut(double progress) => CubicBezier(0.45, 0, 0.55, 1, progress);

    /// <summary>Evaluates a CSS style cubic bezier which starts at (0,0) and ends at (1,1).</summary>
    /// <param name="x1">The first control point, x.</param>
    /// <param name="y1">The first control point, y.</param>
    /// <param name="x2">The second control point, x.</param>
    /// <param name="y2">The second control point, y.</param>
    /// <param name="progress">The progress, clamped to 0-1.</param>
    /// <returns>The eased progress.</returns>
    public static double CubicBezier(double x1, double y1, double x2, double y2, double progress)
    {
        if (progress <= 0)
        {
            return 0;
        }

        if (progress >= 1)
        {
            return 1;
        }

        // x grows with the curve parameter, so a bisection finds the parameter of the progress.
        double low = 0;
        double high = 1;
        for (var i = 0; i < Iterations; i++)
        {
            var middle = (low + high) / 2;
            if (Axis(x1, x2, middle) < progress)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return Axis(y1, y2, (low + high) / 2);
    }

    /// <summary>The progress of a one-time piece which starts at a moment and takes a while.</summary>
    /// <param name="time">The current time.</param>
    /// <param name="start">When the piece starts.</param>
    /// <param name="duration">How long it takes.</param>
    /// <returns>The progress, 0-1.</returns>
    public static double Progress(double time, double start, double duration) =>
        duration <= 0 ? 1 : Math.Clamp((time - start) / duration, 0, 1);

    /// <summary>A value which goes from 0 to 1 and back, with the in-out curve in both directions.</summary>
    /// <param name="time">The current time.</param>
    /// <param name="oneWay">The time of one direction.</param>
    /// <returns>The value, 0-1.</returns>
    public static double Alternate(double time, double oneWay)
    {
        var position = (Math.Max(0, time) / oneWay) % 2;
        return InOut(position <= 1 ? position : 2 - position);
    }

    /// <summary>Interpolates linearly between key frames.</summary>
    /// <param name="progress">The progress, 0-1.</param>
    /// <param name="frames">The key frames in ascending order.</param>
    /// <returns>The value at the progress.</returns>
    public static double KeyFrames(double progress, ReadOnlySpan<(double At, double Value)> frames)
    {
        for (var i = 1; i < frames.Length; i++)
        {
            var (at, value) = frames[i];
            if (progress <= at)
            {
                var (previousAt, previousValue) = frames[i - 1];
                return previousValue + ((value - previousValue) * Progress(progress, previousAt, at - previousAt));
            }
        }

        return frames[^1].Value;
    }

    private static double Axis(double first, double second, double t)
    {
        var rest = 1 - t;
        return (3 * rest * rest * t * first) + (3 * rest * t * t * second) + (t * t * t);
    }
}
