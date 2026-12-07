// <copyright file="SceneView.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

/// <summary>
/// The ruins under the storm: sky, two layers of clouds, lightning, three planes of ruins and two of fog. Every
/// layer is rendered once from Themes/Scene.xaml; the animations only move and fade those pictures.
/// </summary>
public sealed class SceneView : Canvas, IMotionTarget
{
    /// <summary>The number of different bolts.</summary>
    public const int BoltCount = 4;

    private const double CloudLoop = 960;
    private const double BackFogFrom = -130;
    private const double BackFogTo = 110;
    private const double BackFogStill = -70;
    private const double FrontFogFrom = 120;
    private const double FrontFogTo = -120;
    private const double FrontFogStill = 60;
    private const double MountainsShift = 1.5;
    private const double RuinsShift = 3.5;
    private const double GroundShift = 7;

    // The parallax covers 98 % of the way to the pointer in the time of its token.
    private const double ParallaxSettle = 4;

    private static readonly (double At, double Value)[] BoltFrames = [(0, 0), (0.08, 1), (0.2, 0.15), (0.34, 0.85), (1, 0)];
    private static readonly (double At, double Value)[] FlashFrames = [(0, 0), (0.08, 0.15), (0.2, 0.03), (0.34, 0.11), (1, 0)];
    private static readonly (double At, double Value)[] RimFrames = [(0, 0), (0.08, 0.75), (0.2, 0.15), (0.34, 0.55), (1, 0)];

    private readonly List<(Image Image, string Key, Rect ViewBox)> _layers = [];
    private readonly TranslateTransform _farClouds = new();
    private readonly TranslateTransform _nearClouds = new();
    private readonly TranslateTransform _backFog = new(BackFogStill, 0);
    private readonly TranslateTransform _frontFog = new(FrontFogStill, 0);
    private readonly TranslateTransform _mountains = new();
    private readonly TranslateTransform _ruins = new();
    private readonly TranslateTransform _ground = new();
    private readonly Image _skyFlash;
    private readonly Image[] _bolts = new Image[BoltCount];
    private readonly Image[] _rims;
    private readonly Random _random = new();
    private double _renderScale;
    private double _parallax;
    private double _nextStrike = double.NaN;
    private double _strikeStart = double.NegativeInfinity;
    private int _bolt = -1;

    /// <summary>Initializes a new instance of the <see cref="SceneView"/> class.</summary>
    public SceneView()
    {
        this.IsHitTestVisible = false;
        var layer = new Rect(-10, 0, 980, 560);
        var clouds = new Rect(0, 0, 1920, 420);
        var fog = new Rect(0, 0, 1280, 120);

        this.AddLayer("Sky", layer, layer.TopLeft, null);
        this.AddLayer("FarClouds", clouds, clouds.TopLeft, this._farClouds);
        this.AddLayer("NearClouds", clouds, clouds.TopLeft, this._nearClouds);
        this._skyFlash = this.AddLayer("SkyFlash", new Rect(-10, 0, 980, 420), layer.TopLeft, null);
        for (var i = 0; i < BoltCount; i++)
        {
            this._bolts[i] = this.AddLayer("Bolt" + i.ToString(CultureInfo.InvariantCulture), layer, layer.TopLeft, null);
        }

        this.AddLayer("Mountains", layer, layer.TopLeft, this._mountains);
        var mountainsRim = this.AddLayer("MountainsRim", layer, layer.TopLeft, this._mountains);
        this.AddLayer("Calm", layer, layer.TopLeft, null);
        this.AddLayer("Ruins", layer, layer.TopLeft, this._ruins);
        var ruinsRim = this.AddLayer("RuinsRim", layer, layer.TopLeft, this._ruins);
        this.AddLayer("BackFog", fog, new Point(-160, 318), this._backFog);
        this.AddLayer("FrontFog", fog, new Point(-160, 334), this._frontFog);
        var groundLayer = new Rect(-10, 360, 980, 200);
        this.AddLayer("Ground", groundLayer, groundLayer.TopLeft, this._ground);
        var groundRim = this.AddLayer("GroundRim", groundLayer, groundLayer.TopLeft, this._ground);

        this._rims = [mountainsRim, ruinsRim, groundRim];
        this.HideStrike();
        this.Loaded += (_, _) => this.Build();
    }

    /// <summary>Gets or sets the horizontal position of the pointer, -1 to 1, which the parallax follows.</summary>
    public double PointerPosition { get; set; }

    /// <summary>
    /// Gets or sets the device pixels per unit of the pictures. Zero takes the scale of the screen.
    /// </summary>
    public double RenderScale
    {
        get
        {
            return this._renderScale;
        }

        set
        {
            this._renderScale = value;
            this.Build();
        }
    }

    /// <inheritdoc />
    public void Animate(double time, double elapsed)
    {
        this._farClouds.X = -CloudLoop * ((time / Tokens.Seconds("FarClouds")) % 1);
        this._nearClouds.X = -CloudLoop * ((time / Tokens.Seconds("NearClouds")) % 1);
        this._backFog.X = Mix(BackFogFrom, BackFogTo, Easing.Alternate(time, Tokens.Seconds("BackFog")));
        this._frontFog.X = Mix(FrontFogFrom, FrontFogTo, Easing.Alternate(time, Tokens.Seconds("FrontFog")));

        var follow = 1 - Math.Exp(-ParallaxSettle * elapsed / Tokens.Seconds("Parallax"));
        this._parallax += (Math.Clamp(this.PointerPosition, -1, 1) - this._parallax) * follow;
        this.ShiftPlanes(this._parallax);

        if (double.IsNaN(this._nextStrike))
        {
            this._nextStrike = time + this.NextGap();
        }
        else if (time >= this._nextStrike)
        {
            this._strikeStart = time;
            this._bolt = this.NextBolt();
            this._nextStrike = time + this.NextGap();
        }

        var progress = (time - this._strikeStart) / Tokens.Seconds("Lightning");
        if (this._bolt >= 0 && progress < 1)
        {
            this.ShowStrike(this._bolt, progress);
        }
        else
        {
            this.HideStrike();
        }
    }

    /// <inheritdoc />
    public void Rest()
    {
        this._farClouds.X = 0;
        this._nearClouds.X = 0;
        this._backFog.X = BackFogStill;
        this._frontFog.X = FrontFogStill;
        this._parallax = 0;
        this.ShiftPlanes(0);
        this._nextStrike = double.NaN;
        this._strikeStart = double.NegativeInfinity;
        this.HideStrike();
    }

    /// <summary>Shows one moment of a strike.</summary>
    /// <param name="bolt">Which bolt.</param>
    /// <param name="progress">The progress of the strike, 0-1.</param>
    public void ShowStrike(int bolt, double progress)
    {
        for (var i = 0; i < BoltCount; i++)
        {
            this._bolts[i].Opacity = i == bolt ? Easing.KeyFrames(progress, BoltFrames) : 0;
            this._bolts[i].Visibility = this._bolts[i].Opacity > 0 ? Visibility.Visible : Visibility.Hidden;
        }

        Fade(this._skyFlash, Easing.KeyFrames(progress, FlashFrames));
        foreach (var rim in this._rims)
        {
            Fade(rim, Easing.KeyFrames(progress, RimFrames));
        }
    }

    /// <inheritdoc />
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        this.Build();
    }

    private static double Mix(double from, double to, double amount) => from + ((to - from) * amount);

    private static void Fade(UIElement element, double opacity)
    {
        element.Opacity = opacity;
        element.Visibility = opacity > 0 ? Visibility.Visible : Visibility.Hidden;
    }

    private Image AddLayer(string key, Rect viewBox, Point position, Transform? transform)
    {
        var image = new Image
        {
            Width = viewBox.Width,
            Height = viewBox.Height,
            Stretch = Stretch.Fill,
            RenderTransform = transform ?? Transform.Identity,
        };

        // A layer which shows only part of its view box keeps that part where it belongs.
        SetLeft(image, position.X);
        SetTop(image, position.Y);
        this.Children.Add(image);
        this._layers.Add((image, "Scene." + key, viewBox));
        return image;
    }

    private void Build()
    {
        if (!this.IsLoaded && this._renderScale <= 0)
        {
            return;
        }

        var scale = this._renderScale > 0 ? this._renderScale : VisualTreeHelper.GetDpi(this).DpiScaleX;
        foreach (var (image, key, viewBox) in this._layers)
        {
            image.Source = Bitmaps.Render(Tokens.Get<Drawing>(key), viewBox, scale);
        }
    }

    private void ShiftPlanes(double pointer)
    {
        this._mountains.X = -pointer * MountainsShift;
        this._ruins.X = -pointer * RuinsShift;
        this._ground.X = -pointer * GroundShift;
    }

    private void HideStrike() => this.ShowStrike(-1, 1);

    private double NextGap() =>
        Mix(Tokens.Seconds("LightningMinimumGap"), Tokens.Seconds("LightningMaximumGap"), this._random.NextDouble());

    // Never the same bolt twice in a row.
    private int NextBolt()
    {
        if (this._bolt < 0)
        {
            return this._random.Next(BoltCount);
        }

        return (this._bolt + 1 + this._random.Next(BoltCount - 1)) % BoltCount;
    }
}
