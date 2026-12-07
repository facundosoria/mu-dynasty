// <copyright file="SpacedText.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Media;

/// <summary>One line of text with letter spacing, which WPF text blocks cannot do, and an optional dark halo.</summary>
public sealed class SpacedText : FrameworkElement
{
    /// <summary>The text.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(SpacedText),
        new FrameworkPropertyMetadata(string.Empty, Affects));

    /// <summary>The extra space after each letter, in em.</summary>
    public static readonly DependencyProperty TrackingProperty = DependencyProperty.Register(
        nameof(Tracking),
        typeof(double),
        typeof(SpacedText),
        new FrameworkPropertyMetadata(0d, Affects));

    /// <summary>Whether the text is shown in upper case.</summary>
    public static readonly DependencyProperty UppercaseProperty = DependencyProperty.Register(
        nameof(Uppercase),
        typeof(bool),
        typeof(SpacedText),
        new FrameworkPropertyMetadata(true, Affects));

    /// <summary>The brush of the halo behind the letters.</summary>
    public static readonly DependencyProperty HaloProperty = DependencyProperty.Register(
        nameof(Halo),
        typeof(Brush),
        typeof(SpacedText),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The font family.</summary>
    public static readonly DependencyProperty FontFamilyProperty = TextElement.FontFamilyProperty.AddOwner(typeof(SpacedText));

    /// <summary>The font size.</summary>
    public static readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(typeof(SpacedText));

    /// <summary>The font weight.</summary>
    public static readonly DependencyProperty FontWeightProperty = TextElement.FontWeightProperty.AddOwner(typeof(SpacedText));

    /// <summary>The brush of the letters.</summary>
    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
        typeof(SpacedText),
        new FrameworkPropertyMetadata(
            Brushes.Black,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    private const FrameworkPropertyMetadataOptions Affects =
        FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender;

    private const double HaloOpacity = 0.22;
    private static readonly double[] HaloWidths = [12, 8, 5, 3];

    /// <summary>Gets or sets the text.</summary>
    public string? Text
    {
        get => (string?)this.GetValue(TextProperty);
        set => this.SetValue(TextProperty, value);
    }

    /// <summary>Gets or sets the extra space after each letter, in em.</summary>
    public double Tracking
    {
        get => (double)this.GetValue(TrackingProperty);
        set => this.SetValue(TrackingProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the text is shown in upper case.</summary>
    public bool Uppercase
    {
        get => (bool)this.GetValue(UppercaseProperty);
        set => this.SetValue(UppercaseProperty, value);
    }

    /// <summary>Gets or sets the brush of the halo.</summary>
    public Brush? Halo
    {
        get => (Brush?)this.GetValue(HaloProperty);
        set => this.SetValue(HaloProperty, value);
    }

    /// <summary>Gets or sets the font family.</summary>
    public FontFamily FontFamily
    {
        get => (FontFamily)this.GetValue(FontFamilyProperty);
        set => this.SetValue(FontFamilyProperty, value);
    }

    /// <summary>Gets or sets the font size.</summary>
    public double FontSize
    {
        get => (double)this.GetValue(FontSizeProperty);
        set => this.SetValue(FontSizeProperty, value);
    }

    /// <summary>Gets or sets the font weight.</summary>
    public FontWeight FontWeight
    {
        get => (FontWeight)this.GetValue(FontWeightProperty);
        set => this.SetValue(FontWeightProperty, value);
    }

    /// <summary>Gets or sets the brush of the letters.</summary>
    public Brush Foreground
    {
        get => (Brush)this.GetValue(ForegroundProperty);
        set => this.SetValue(ForegroundProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0;
        double height = 0;
        var space = this.Tracking * this.FontSize;
        foreach (var piece in this.Pieces())
        {
            width += piece.WidthIncludingTrailingWhitespace + space;
            height = Math.Max(height, piece.Height);
        }

        return new Size(Math.Max(0, width - space), height);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var space = this.Tracking * this.FontSize;
        double x = 0;
        foreach (var piece in this.Pieces())
        {
            var origin = new Point(x, 0);
            if (this.Halo is { } halo)
            {
                var letters = piece.BuildGeometry(new Point(x, 2));
                drawingContext.PushOpacity(HaloOpacity);
                foreach (var width in HaloWidths)
                {
                    drawingContext.DrawGeometry(null, new Pen(halo, width) { LineJoin = PenLineJoin.Round }, letters);
                }

                drawingContext.Pop();
            }

            drawingContext.DrawText(piece, origin);
            x += piece.WidthIncludingTrailingWhitespace + space;
        }
    }

    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() => new SpacedTextAutomationPeer(this);

    // Without letter spacing the line stays whole, which keeps its kerning.
    private IEnumerable<FormattedText> Pieces()
    {
        var text = this.Text ?? string.Empty;
        if (this.Uppercase)
        {
            text = text.ToUpper(CultureInfo.CurrentCulture);
        }

        if (text.Length == 0)
        {
            yield break;
        }

        var typeface = new Typeface(this.FontFamily, FontStyles.Normal, this.FontWeight, FontStretches.Normal);
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        FormattedText Format(string value) => new(
            value,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            typeface,
            this.FontSize,
            this.Foreground,
            pixelsPerDip);

        if (this.Tracking == 0)
        {
            yield return Format(text);
            yield break;
        }

        var characters = StringInfo.GetTextElementEnumerator(text);
        while (characters.MoveNext())
        {
            yield return Format(characters.GetTextElement());
        }
    }
}
