// <copyright file="StarField.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Windows;
using System.Windows.Media;

/// <summary>A few cold motes which rise slowly.</summary>
public sealed class StarField : FrameworkElement, IMotionTarget
{
    private const int Count = 18;
    private const double Floor = 420;
    private const double Span = 960;
    private const double HaloRadius = 3.2;
    private const double HaloOpacity = 0.22;
    private const double HighestOpacity = 0.55;
    private const double SwaySpeed = 0.35;
    private const long Multiplier = 16807;
    private const long Modulus = 2147483647;

    private readonly VisualCollection _visuals;
    private readonly (double X, double Y, double Radius, double Speed, double Sway, double Phase)[] _motes;

    /// <summary>Initializes a new instance of the <see cref="StarField"/> class.</summary>
    public StarField()
    {
        this._visuals = new VisualCollection(this);
        this.IsHitTestVisible = false;

        // A fixed sequence, so that every start and every capture shows the same sky.
        long seed = 7;
        double Next()
        {
            seed = (seed * Multiplier) % Modulus;
            return (double)seed / Modulus;
        }

        this._motes = Enumerable.Range(0, Count)
            .Select(_ => (Next() * Span, Next() * Floor, 0.7 + (Next() * 1.2), 5 + (Next() * 9), 4 + (Next() * 14), Next() * Math.Tau))
            .ToArray();
        this.Loaded += (_, _) => this.Draw();
    }

    /// <inheritdoc />
    protected override int VisualChildrenCount => this._visuals.Count;

    /// <inheritdoc />
    public void Animate(double time, double elapsed)
    {
        this.Draw();
        for (var i = 0; i < this._visuals.Count; i++)
        {
            var mote = this._motes[i];
            var y = (((mote.Y - (time * mote.Speed)) % Floor) + Floor) % Floor;
            var visual = (DrawingVisual)this._visuals[i];
            visual.Offset = new Vector(mote.X + (Math.Sin(mote.Phase + (time * SwaySpeed)) * mote.Sway), y);
            visual.Opacity = HighestOpacity * Math.Sin(Math.PI * y / Floor);
        }

        this.Visibility = Visibility.Visible;
    }

    /// <inheritdoc />
    public void Rest() => this.Visibility = Visibility.Hidden;

    /// <inheritdoc />
    protected override Visual GetVisualChild(int index) => this._visuals[index];

    private void Draw()
    {
        if (this._visuals.Count > 0)
        {
            return;
        }

        var brush = Tokens.Brush("Umbra.Brush.AmethystLight");
        var halo = brush.Clone();
        halo.Opacity = HaloOpacity;
        halo.Freeze();
        foreach (var mote in this._motes)
        {
            var visual = new DrawingVisual { Opacity = 0 };
            using (var context = visual.RenderOpen())
            {
                context.DrawEllipse(halo, null, default, mote.Radius * HaloRadius, mote.Radius * HaloRadius);
                context.DrawEllipse(brush, null, default, mote.Radius, mote.Radius);
            }

            this._visuals.Add(visual);
        }
    }
}
