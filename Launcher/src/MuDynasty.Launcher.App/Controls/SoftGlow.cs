// <copyright file="SoftGlow.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Windows;
using System.Windows.Media;

/// <summary>The light around the main button, drawn with a few faint rectangles instead of a live blur.</summary>
public sealed class SoftGlow : FrameworkElement, IMotionTarget
{
    /// <summary>The color of the light.</summary>
    public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
        nameof(Color),
        typeof(Color),
        typeof(SoftGlow),
        new FrameworkPropertyMetadata(default(Color), FrameworkPropertyMetadataOptions.AffectsRender));

    private const int Steps = 12;
    private const double Reach = 22;
    private const double StepOpacity = 0.13;
    private const double Dimmest = 0.45;

    /// <summary>Initializes a new instance of the <see cref="SoftGlow"/> class.</summary>
    public SoftGlow() => this.IsHitTestVisible = false;

    /// <summary>Gets or sets the color of the light.</summary>
    public Color Color
    {
        get => (Color)this.GetValue(ColorProperty);
        set => this.SetValue(ColorProperty, value);
    }

    /// <inheritdoc />
    public void Animate(double time, double elapsed) =>
        this.Opacity = Dimmest + ((1 - Dimmest) * Easing.Alternate(time, Tokens.Seconds("ButtonGlow")));

    /// <inheritdoc />
    public void Rest() => this.Opacity = 1;

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var brush = new SolidColorBrush(this.Color) { Opacity = StepOpacity };
        brush.Freeze();
        for (var step = 1; step <= Steps; step++)
        {
            var grow = Reach * step / Steps;
            var area = new Rect(-grow, -grow, this.ActualWidth + (2 * grow), this.ActualHeight + (2 * grow));
            drawingContext.DrawRoundedRectangle(brush, null, area, grow, grow);
        }
    }
}
