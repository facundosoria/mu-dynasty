// <copyright file="MotionClock.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Diagnostics;
using System.Windows.Threading;

/// <summary>
/// One timer drives every animation, at most 30 frames per second. A layered window copies all its pixels for
/// every frame, so a single place decides when frames happen and when none are drawn at all.
/// </summary>
public sealed class MotionClock
{
    /// <summary>The highest frame rate.</summary>
    public const int FramesPerSecond = 30;

    // A longer gap (a busy computer, a dragged window) must not make the animations jump.
    private const double LongestStep = 0.25;

    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _sinceFrame = new();
    private readonly List<IMotionTarget> _targets = [];

    /// <summary>Initializes a new instance of the <see cref="MotionClock"/> class.</summary>
    public MotionClock()
    {
        this._timer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromSeconds(1.0 / FramesPerSecond),
        };
        this._timer.Tick += (_, _) => this.Step();
    }

    /// <summary>Gets the seconds which the animations have run.</summary>
    public double Time { get; private set; }

    /// <summary>Gets a value indicating whether frames are drawn.</summary>
    public bool IsRunning => this._timer.IsEnabled;

    /// <summary>Adds an animated part.</summary>
    /// <param name="target">The part.</param>
    public void Add(IMotionTarget target) => this._targets.Add(target);

    /// <summary>Starts or continues the animations from where they stopped.</summary>
    public void Start()
    {
        if (this.IsRunning)
        {
            return;
        }

        this.Show(this.Time, 0);
        this._sinceFrame.Restart();
        this._timer.Start();
    }

    /// <summary>Keeps the current frame on the screen and draws no further one.</summary>
    public void Pause()
    {
        this._timer.Stop();
        this._sinceFrame.Reset();
    }

    /// <summary>Stops and shows the still state.</summary>
    public void Rest()
    {
        this.Pause();
        foreach (var target in this._targets)
        {
            target.Rest();
        }
    }

    private void Step()
    {
        var elapsed = Math.Min(this._sinceFrame.Elapsed.TotalSeconds, LongestStep);
        this._sinceFrame.Restart();
        this.Time += elapsed;
        this.Show(this.Time, elapsed);
    }

    private void Show(double time, double elapsed)
    {
        foreach (var target in this._targets)
        {
            target.Animate(time, elapsed);
        }
    }
}
