// <copyright file="StatusDot.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Windows;
using System.Windows.Media;

/// <summary>The dot of the server state, with a ring which pulses.</summary>
public sealed class StatusDot : FrameworkElement, IMotionTarget
{
    /// <summary>The brush of the dot.</summary>
    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill),
        typeof(Brush),
        typeof(StatusDot),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    private const double GlowRadius = 9;
    private const double GlowOpacity = 0.25;
    private const double RingGrowth = 1.8;
    private const double RingOpacity = 0.8;
    private const double RingEnd = 0.7;

    private double? _ping;

    /// <summary>Gets or sets the brush of the dot.</summary>
    public Brush? Fill
    {
        get => (Brush?)this.GetValue(FillProperty);
        set => this.SetValue(FillProperty, value);
    }

    /// <inheritdoc />
    public void Animate(double time, double elapsed)
    {
        this._ping = (time / Tokens.Seconds("Ping")) % 1;
        this.InvalidateVisual();
    }

    /// <inheritdoc />
    public void Rest()
    {
        this._ping = null;
        this.InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        if (this.Fill is not { } fill)
        {
            return;
        }

        var center = new Point(this.ActualWidth / 2, this.ActualHeight / 2);
        var radius = Math.Min(this.ActualWidth, this.ActualHeight) / 2;
        drawingContext.PushOpacity(GlowOpacity);
        drawingContext.DrawEllipse(fill, null, center, GlowRadius * 0.75, GlowRadius * 0.75);
        drawingContext.Pop();
        drawingContext.DrawEllipse(fill, null, center, radius, radius);

        if (this._ping is { } ping && ping < RingEnd)
        {
            var progress = Easing.OutSoft(ping / RingEnd);
            var ring = (radius + 1) * (1 + (RingGrowth * progress));
            drawingContext.PushOpacity(RingOpacity * (1 - progress));
            drawingContext.DrawEllipse(null, new Pen(fill, 1), center, ring, ring);
            drawingContext.Pop();
        }
    }
}
