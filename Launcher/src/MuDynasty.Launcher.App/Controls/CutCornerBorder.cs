// <copyright file="CutCornerBorder.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

/// <summary>A border with corners cut at 45 degrees. It clips its content to the same outline.</summary>
public sealed class CutCornerBorder : Decorator
{
    /// <summary>The length of each cut.</summary>
    public static readonly DependencyProperty CutProperty = Register(nameof(Cut), default(CornerRadius));

    /// <summary>The fill.</summary>
    public static readonly DependencyProperty BackgroundProperty = Register<Brush?>(nameof(Background), null);

    /// <summary>The brush of the outline.</summary>
    public static readonly DependencyProperty BorderBrushProperty = Register<Brush?>(nameof(BorderBrush), null);

    /// <summary>The width of the outline.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = Register(nameof(BorderThickness), 0d);

    /// <summary>The color of a light which falls inwards from the outline.</summary>
    public static readonly DependencyProperty InnerGlowProperty = Register(nameof(InnerGlow), default(Color));

    /// <summary>How far the inner light reaches.</summary>
    public static readonly DependencyProperty InnerGlowSizeProperty = Register(nameof(InnerGlowSize), 0d);

    private const int GlowSteps = 8;
    private const double GlowStrength = 0.8;

    /// <summary>Gets or sets the length of each cut.</summary>
    public CornerRadius Cut
    {
        get => (CornerRadius)this.GetValue(CutProperty);
        set => this.SetValue(CutProperty, value);
    }

    /// <summary>Gets or sets the fill.</summary>
    public Brush? Background
    {
        get => (Brush?)this.GetValue(BackgroundProperty);
        set => this.SetValue(BackgroundProperty, value);
    }

    /// <summary>Gets or sets the brush of the outline.</summary>
    public Brush? BorderBrush
    {
        get => (Brush?)this.GetValue(BorderBrushProperty);
        set => this.SetValue(BorderBrushProperty, value);
    }

    /// <summary>Gets or sets the width of the outline.</summary>
    public double BorderThickness
    {
        get => (double)this.GetValue(BorderThicknessProperty);
        set => this.SetValue(BorderThicknessProperty, value);
    }

    /// <summary>Gets or sets the color of the inner light.</summary>
    public Color InnerGlow
    {
        get => (Color)this.GetValue(InnerGlowProperty);
        set => this.SetValue(InnerGlowProperty, value);
    }

    /// <summary>Gets or sets how far the inner light reaches.</summary>
    public double InnerGlowSize
    {
        get => (double)this.GetValue(InnerGlowSizeProperty);
        set => this.SetValue(InnerGlowSizeProperty, value);
    }

    /// <summary>Builds the outline of a rectangle with cut corners.</summary>
    /// <param name="area">The rectangle.</param>
    /// <param name="cut">The length of each cut.</param>
    /// <returns>The outline.</returns>
    public static Geometry Outline(Rect area, CornerRadius cut)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new Point(area.Left + cut.TopLeft, area.Top), true, true);
            context.PolyLineTo(
                [
                    new Point(area.Right - cut.TopRight, area.Top),
                    new Point(area.Right, area.Top + cut.TopRight),
                    new Point(area.Right, area.Bottom - cut.BottomRight),
                    new Point(area.Right - cut.BottomRight, area.Bottom),
                    new Point(area.Left + cut.BottomLeft, area.Bottom),
                    new Point(area.Left, area.Bottom - cut.BottomLeft),
                    new Point(area.Left, area.Top + cut.TopLeft),
                ],
                true,
                false);
        }

        geometry.Freeze();
        return geometry;
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size constraint)
    {
        var border = this.BorderThickness * 2;
        if (this.Child is not { } child)
        {
            return new Size(border, border);
        }

        child.Measure(new Size(Math.Max(0, constraint.Width - border), Math.Max(0, constraint.Height - border)));
        return new Size(child.DesiredSize.Width + border, child.DesiredSize.Height + border);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        if (this.Child is { } child)
        {
            var border = this.BorderThickness;
            var area = new Rect(
                border,
                border,
                Math.Max(0, arrangeSize.Width - (2 * border)),
                Math.Max(0, arrangeSize.Height - (2 * border)));
            child.Arrange(area);
        }

        return arrangeSize;
    }

    /// <inheritdoc />
    protected override Geometry GetLayoutClip(Size layoutSlotSize) =>
        Outline(new Rect(this.RenderSize), this.Cut);

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var half = this.BorderThickness / 2;
        var area = new Rect(
            half,
            half,
            Math.Max(0, this.ActualWidth - this.BorderThickness),
            Math.Max(0, this.ActualHeight - this.BorderThickness));
        var outline = Outline(area, this.Cut);
        drawingContext.DrawGeometry(this.Background, null, outline);

        if (this.InnerGlowSize > 0 && this.InnerGlow.A > 0)
        {
            // Strokes of growing width add up towards the edge; the clip keeps their outer half out.
            var light = new SolidColorBrush(this.InnerGlow) { Opacity = GlowStrength / GlowSteps };
            light.Freeze();
            drawingContext.PushClip(outline);
            for (var step = 1; step <= GlowSteps; step++)
            {
                drawingContext.DrawGeometry(null, new Pen(light, 2 * this.InnerGlowSize * step / GlowSteps), outline);
            }

            drawingContext.Pop();
        }

        if (this.BorderBrush is { } brush && this.BorderThickness > 0)
        {
            drawingContext.DrawGeometry(null, new Pen(brush, this.BorderThickness), outline);
        }
    }

    private static DependencyProperty Register<T>(string name, T defaultValue) => DependencyProperty.Register(
        name,
        typeof(T),
        typeof(CutCornerBorder),
        new FrameworkPropertyMetadata(
            defaultValue,
            FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsArrange));
}
