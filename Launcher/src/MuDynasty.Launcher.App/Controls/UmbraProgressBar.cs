// <copyright file="UmbraProgressBar.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MuDynasty.Launcher.App.ViewModels;

/// <summary>The slanted progress bar with a light which crosses it.</summary>
public sealed class UmbraProgressBar : ProgressBar, IMotionTarget
{
    /// <summary>The look of the bar.</summary>
    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind),
        typeof(BarKind),
        typeof(UmbraProgressBar),
        new FrameworkPropertyMetadata(BarKind.Progress, FrameworkPropertyMetadataOptions.AffectsRender));

    private const double Slant = 4;
    private const double ShineWidth = 120;
    private const double ShineEnd = 420;
    private const double SegmentShare = 0.34;
    private const double SegmentStart = -1;
    private const double SegmentEnd = 2.95;
    private const double SegmentStill = 0.97;

    private double? _time;

    /// <summary>Gets or sets the look of the bar.</summary>
    public BarKind Kind
    {
        get => (BarKind)this.GetValue(KindProperty);
        set => this.SetValue(KindProperty, value);
    }

    /// <inheritdoc />
    public void Animate(double time, double elapsed)
    {
        this._time = time;
        if (this.Kind is BarKind.Indeterminate or BarKind.Progress or BarKind.Full)
        {
            this.InvalidateVisual();
        }
    }

    /// <inheritdoc />
    public void Rest()
    {
        this._time = null;
        this.InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var width = this.ActualWidth;
        var height = this.ActualHeight;
        var track = Polygon(new Point(Slant, 0), new Point(width, 0), new Point(width - Slant, height), new Point(0, height));
        drawingContext.PushClip(track);
        drawingContext.DrawRectangle(Tokens.Brush("Umbra.Brush.VioletDeep"), null, new Rect(0, 0, width, height));

        if (this.Kind == BarKind.Indeterminate)
        {
            var segment = width * SegmentShare;
            var position = this._time is { } time
                ? SegmentStart + ((SegmentEnd - SegmentStart) * Easing.InOut((time / Tokens.Seconds("BarIndeterminate")) % 1))
                : SegmentStill;
            drawingContext.DrawRectangle(
                Tokens.Brush("Umbra.Gradient.ProgressIndeterminate"),
                null,
                new Rect(position * segment, 0, segment, height));
        }
        else
        {
            this.DrawFill(drawingContext, width, height);
        }

        drawingContext.Pop();
    }

    private static StreamGeometry Polygon(params Point[] points)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(points[0], true, true);
            context.PolyLineTo(points[1..], false, false);
        }

        geometry.Freeze();
        return geometry;
    }

    private void DrawFill(DrawingContext drawingContext, double width, double height)
    {
        var share = this.Maximum > this.Minimum ? (this.Value - this.Minimum) / (this.Maximum - this.Minimum) : 0;
        var filled = width * Math.Clamp(share, 0, 1);
        if (filled <= Slant)
        {
            return;
        }

        var fill = Polygon(new Point(0, 0), new Point(filled, 0), new Point(filled - Slant, height), new Point(0, height));
        var brush = Tokens.Brush(this.Kind == BarKind.Paused ? "Umbra.Gradient.ProgressPaused" : "Umbra.Gradient.Progress");
        drawingContext.DrawGeometry(brush, null, fill);

        if (this.Kind != BarKind.Paused && this._time is { } time)
        {
            var period = Tokens.Seconds(this.Kind == BarKind.Full ? "BarShineFull" : "BarShine");
            var left = -ShineWidth + ((ShineEnd + ShineWidth) * ((time / period) % 1));
            drawingContext.PushClip(fill);
            drawingContext.DrawRectangle(Tokens.Brush("Umbra.Gradient.Shine"), null, new Rect(left, 0, ShineWidth, height));
            drawingContext.Pop();
        }
    }
}
