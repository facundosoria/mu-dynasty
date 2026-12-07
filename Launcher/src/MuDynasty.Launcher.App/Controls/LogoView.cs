// <copyright file="LogoView.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using MuDynasty.Launcher.App.Resources;

/// <summary>
/// The logo with its aura: an entrance which plays once, wings which breathe and a silver reflection which
/// crosses the name.
/// </summary>
public sealed class LogoView : Canvas, IMotionTarget
{
    private const double ViewLeft = 126;
    private const double ViewTop = 40;
    private const double ViewWidth = 549;
    private const double ViewHeight = 480;
    private const double Fold = 40;
    private const double FoldedScale = 0.18;
    private const double FeatherStart = 0.12;
    private const double FeatherStep = 0.06;
    private const double FeatherDuration = 0.65;
    private const double FeatherOpaqueAt = 0.35;
    private const double RiseDistance = 50;
    private const double GlowBlur = 17;
    private const double GlowRest = 0.25;
    private const double GlowLow = 0.15;
    private const double GlowHigh = 0.85;
    private const double AuraLowOpacity = 0.6;
    private const double AuraLowScale = 0.96;
    private const double AuraHighScale = 1.04;
    private const double SheenTravel = 680;

    private readonly Canvas _art = new();
    private readonly Image _aura = new();
    private readonly Image _wingGlow = new();
    private readonly List<(Path Path, ScaleTransform Scale, RotateTransform Turn, double Fold, int Order)> _feathers = [];
    private readonly ScaleTransform _coreScale = new(1, 1, 400, 245);
    private readonly ScaleTransform _letterScale = new(1, 1, 400, 250);
    private readonly ScaleTransform _gemScale = new(1, 1, 400, 314);
    private readonly TranslateTransform _nameRise = new();
    private readonly TranslateTransform _subtitleRise = new();
    private readonly TranslateTransform _sheenMove = new();
    private readonly ScaleTransform _auraScale = new();
    private Canvas _core = new();
    private Canvas _letter = new();
    private Canvas _gem = new();
    private Canvas _name = new();
    private Canvas _subtitle = new();
    private Path _sheen = new();
    private LogoArt? _logo;
    private bool _entranceDone;
    private double _entranceEnd;
    private double _renderScale;

    /// <summary>Initializes a new instance of the <see cref="LogoView"/> class.</summary>
    public LogoView()
    {
        this.IsHitTestVisible = false;
        AutomationProperties.SetName(this, Strings.LogoName);
        this.Loaded += (_, _) => this.RenderImages();
    }

    /// <summary>Gets or sets the device pixels per unit of the pictures. Zero takes the scale of the screen.</summary>
    public double RenderScale
    {
        get
        {
            return this._renderScale;
        }

        set
        {
            this._renderScale = value;
            this.RenderImages();
        }
    }

    /// <inheritdoc />
    public override void EndInit()
    {
        base.EndInit();
        this.Build();
    }

    /// <inheritdoc />
    public void Animate(double time, double elapsed)
    {
        var entrance = Tokens.Seconds("Entrance");
        if (!this._entranceDone && time < entrance)
        {
            this.ShowEntrance(time);
            return;
        }

        if (!this._entranceDone)
        {
            this.FinishEntrance(entrance);
        }

        var since = time - this._entranceEnd;
        var breathe = Easing.Alternate(since, Tokens.Seconds("Breathe") / 2);
        this._wingGlow.Opacity = GlowLow + ((GlowHigh - GlowLow) * breathe);
        this.ShowAura(Easing.Alternate(time, Tokens.Seconds("Aura")));

        var sinceSheen = since - Tokens.Seconds("SheenDelay");
        var phase = sinceSheen % Tokens.Seconds("SheenPeriod");
        var sweep = Tokens.Seconds("SheenSweep");
        var sweeping = sinceSheen >= 0 && phase < sweep;
        this._sheen.Visibility = sweeping ? Visibility.Visible : Visibility.Hidden;
        if (sweeping)
        {
            this._sheenMove.X = SheenTravel * Easing.InOut(phase / sweep);
        }
    }

    /// <inheritdoc />
    public void Rest()
    {
        // Switching the animations off during the entrance jumps to its end; it never plays again.
        this.FinishEntrance(0);
        this._wingGlow.Opacity = GlowRest;
        this.ShowAura(1);
        this._sheen.Visibility = Visibility.Hidden;
    }

    /// <inheritdoc />
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        this.RenderImages();
    }

    private static Path Shape(Geometry geometry, string? fill, string? stroke = null, double width = 0) => new()
    {
        Data = geometry,
        Fill = fill is null ? null : Tokens.Brush(fill),
        Stroke = stroke is null ? null : Tokens.Brush(stroke),
        StrokeThickness = width,
    };

    private static Canvas Group(Transform transform, params UIElement[] children)
    {
        var group = new Canvas { RenderTransform = transform };
        foreach (var child in children)
        {
            group.Children.Add(child);
        }

        return group;
    }

    private static void Appear(UIElement element, double progress) => element.Opacity = Math.Clamp(progress, 0, 1);

    private void Build()
    {
        var resource = Application.GetResourceStream(
            new Uri("/MuDynasty.Launcher.App;component/Assets/Logo/mu-dynasty-logo.svg", UriKind.Relative));
        using (var stream = resource.Stream)
        {
            this._logo = LogoArt.Load(stream);
        }

        var scale = this.Width / ViewWidth;
        var auraWidth = Tokens.Get<double>("Umbra.Size.AuraWidth");
        var auraHeight = Tokens.Get<double>("Umbra.Size.AuraHeight");
        this._aura.Width = auraWidth;
        this._aura.Height = auraHeight;
        this._aura.RenderTransform = this._auraScale;
        this._aura.RenderTransformOrigin = new Point(0.5, 0.5);
        SetLeft(this._aura, Tokens.Get<double>("Umbra.Position.AuraLeft") - Tokens.Get<double>("Umbra.Position.LogoLeft"));
        SetTop(this._aura, Tokens.Get<double>("Umbra.Position.AuraTop") - Tokens.Get<double>("Umbra.Position.LogoTop"));
        this._wingGlow.Width = this.Width;
        this._wingGlow.Height = this.Height;

        var art = new TransformGroup();
        art.Children.Add(new TranslateTransform(-ViewLeft, -ViewTop));
        art.Children.Add(new ScaleTransform(scale, scale));
        this._art.RenderTransform = art;

        this.AddWing(this._logo.LeftFeathers, "Umbra.Gradient.FeatherLeft", new Point(356, 246), -Fold);
        this.AddWing(this._logo.RightFeathers, "Umbra.Gradient.FeatherRight", new Point(444, 246), Fold);

        this._core = Group(
            this._coreScale,
            Shape(this._logo.Core, "Umbra.Brush.Night", "Umbra.Gradient.LogoSilver", 5),
            Shape(this._logo.CoreLine, null, "Umbra.Brush.Amethyst", 1.2));
        ((Path)this._core.Children[1]).Opacity = 0.6;
        this._letter = Group(this._letterScale, Shape(this._logo.Letter, "Umbra.Gradient.LogoSilver"));
        this._gem = Group(this._gemScale, Shape(this._logo.Gem, "Umbra.Gradient.Gem"));

        // The reflection is a slanted band which is only visible inside the letters of the name.
        this._sheen = Shape(Geometry.Parse("M70,370 H160 L120,490 H30 Z"), "Umbra.Gradient.Sheen");
        this._sheen.RenderTransform = this._sheenMove;
        this._sheen.Visibility = Visibility.Hidden;
        var reflection = new Canvas { Clip = this._logo.Name };
        reflection.Children.Add(this._sheen);
        this._name = Group(this._nameRise, Shape(this._logo.Name, "Umbra.Gradient.LogoSilver"), reflection);
        this._subtitle = Group(
            this._subtitleRise,
            Shape(this._logo.SubtitleLines, null, "Umbra.Brush.Amethyst", 1.2),
            Shape(this._logo.Subtitle, "Umbra.Brush.AmethystLight"));

        foreach (var piece in new[] { this._core, this._letter, this._gem, this._name, this._subtitle })
        {
            this._art.Children.Add(piece);
        }

        this.Children.Add(this._aura);
        this.Children.Add(this._wingGlow);
        this.Children.Add(this._art);
        this._wingGlow.Opacity = GlowRest;
    }

    // The file lists each wing from the top feather; the entrance unfolds them from the bottom one.
    private void AddWing(IReadOnlyList<Geometry> feathers, string fill, Point root, double fold)
    {
        for (var i = 0; i < feathers.Count; i++)
        {
            var path = Shape(feathers[i], fill, "Umbra.Brush.Obsidian", 1.5);
            var scale = new ScaleTransform(1, 1, root.X, root.Y);
            var turn = new RotateTransform(0, root.X, root.Y);
            var transform = new TransformGroup();
            transform.Children.Add(scale);
            transform.Children.Add(turn);
            path.RenderTransform = transform;
            this._art.Children.Add(path);
            this._feathers.Add((path, scale, turn, fold, feathers.Count - 1 - i));
        }
    }

    private void RenderImages()
    {
        if (this._logo is null || (!this.IsLoaded && this._renderScale <= 0))
        {
            return;
        }

        var dpi = this._renderScale > 0 ? this._renderScale : VisualTreeHelper.GetDpi(this).DpiScaleX;
        var scale = this.Width / ViewWidth;
        var wings = new GeometryGroup { FillRule = FillRule.Nonzero };
        foreach (var feather in this._logo.LeftFeathers.Concat(this._logo.RightFeathers))
        {
            wings.Children.Add(feather);
        }

        var transform = new TransformGroup();
        transform.Children.Add(new TranslateTransform(-ViewLeft, -ViewTop));
        transform.Children.Add(new ScaleTransform(scale, this.Height / ViewHeight));
        wings.Transform = transform;
        this._wingGlow.Source = Bitmaps.Blurred(
            wings,
            Tokens.Brush("Umbra.Brush.Amethyst"),
            GlowBlur,
            new Size(this.Width, this.Height),
            dpi);

        var area = new Rect(0, 0, this._aura.Width, this._aura.Height);
        var aura = new GeometryDrawing(
            Tokens.Brush("Umbra.Gradient.Aura"),
            null,
            new EllipseGeometry(area));
        this._aura.Source = Bitmaps.Render(aura, area, dpi);
    }

    private void ShowEntrance(double time)
    {
        var core = Easing.OutSoft(Easing.Progress(time, 0, 0.4));
        Appear(this._core, core);
        this._coreScale.ScaleX = this._coreScale.ScaleY = 0.7 + (0.3 * core);

        foreach (var (path, scale, turn, fold, order) in this._feathers)
        {
            var linear = Easing.Progress(time, FeatherStart + (order * FeatherStep), FeatherDuration);
            var eased = Easing.OutSoft(linear);
            Appear(path, linear <= 0 ? 0 : Easing.OutSoft(linear / FeatherOpaqueAt));
            scale.ScaleX = scale.ScaleY = FoldedScale + ((1 - FoldedScale) * eased);
            turn.Angle = fold * (1 - eased);
        }

        var letter = Easing.OutSoft(Easing.Progress(time, 0.5, 0.45));
        Appear(this._letter, letter);
        this._letterScale.ScaleX = this._letterScale.ScaleY = 1.35 - (0.35 * letter);

        var gem = Easing.OutSoft(Easing.Progress(time, 0.7, 0.4));
        Appear(this._gem, gem);
        this._gemScale.ScaleX = this._gemScale.ScaleY = gem;

        var name = Easing.OutSoft(Easing.Progress(time, 0.75, 0.65));
        Appear(this._name, name);
        this._nameRise.Y = RiseDistance * (1 - name);

        var subtitle = Easing.OutSoft(Easing.Progress(time, 0.9, 0.6));
        Appear(this._subtitle, subtitle);
        this._subtitleRise.Y = RiseDistance * (1 - subtitle);

        this._wingGlow.Opacity = GlowLow * subtitle;
        this.ShowAura(0);
        this._sheen.Visibility = Visibility.Hidden;
    }

    private void FinishEntrance(double end)
    {
        if (this._entranceDone)
        {
            return;
        }

        this.ShowEntrance(Tokens.Seconds("Entrance"));
        this._entranceDone = true;
        this._entranceEnd = end;
    }

    private void ShowAura(double amount)
    {
        this._aura.Opacity = AuraLowOpacity + ((1 - AuraLowOpacity) * amount);
        this._auraScale.ScaleX = this._auraScale.ScaleY = AuraLowScale + ((AuraHighScale - AuraLowScale) * amount);
    }
}
