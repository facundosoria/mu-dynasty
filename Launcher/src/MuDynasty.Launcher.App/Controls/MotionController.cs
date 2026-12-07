// <copyright file="MotionController.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

/// <summary>Runs, pauses or stops the clock of a window.</summary>
public sealed class MotionController : IDisposable
{
    private static readonly TimeSpan CoverCheckInterval = TimeSpan.FromSeconds(1);

    private readonly Window _window;
    private readonly MotionClock _clock;
    private readonly DispatcherTimer _coverCheck;
    private bool _playerAnimations = true;
    private bool _covered;
    private MotionMode? _mode;

    /// <summary>Initializes a new instance of the <see cref="MotionController"/> class.</summary>
    /// <param name="window">The window.</param>
    /// <param name="clock">The clock of the window.</param>
    public MotionController(Window window, MotionClock clock)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(clock);
        this._window = window;
        this._clock = clock;
        this._coverCheck = new DispatcherTimer(DispatcherPriority.Background) { Interval = CoverCheckInterval };
        this._coverCheck.Tick += this.OnCoverCheck;
        window.StateChanged += this.OnStateChanged;
        SystemParameters.StaticPropertyChanged += this.OnSystemParameterChanged;
    }

    /// <summary>Gets or sets a value indicating whether the player wants animations.</summary>
    public bool PlayerAnimations
    {
        get
        {
            return this._playerAnimations;
        }

        set
        {
            this._playerAnimations = value;
            this.Update();
        }
    }

    /// <summary>Applies the current settings and visibility.</summary>
    public void Update()
    {
        var mode = MotionPolicy.Decide(
            SystemParameters.ClientAreaAnimation,
            this.PlayerAnimations,
            this._window.WindowState == WindowState.Minimized,
            this._covered);
        if (mode != MotionMode.Still)
        {
            this._coverCheck.Start();
        }
        else
        {
            this._coverCheck.Stop();
        }

        if (mode == this._mode)
        {
            return;
        }

        this._mode = mode;
        switch (mode)
        {
            case MotionMode.Running:
                this._clock.Start();
                break;
            case MotionMode.Paused:
                this._clock.Pause();
                break;
            default:
                this._clock.Rest();
                break;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        this._coverCheck.Stop();
        this._clock.Pause();
        this._window.StateChanged -= this.OnStateChanged;
        SystemParameters.StaticPropertyChanged -= this.OnSystemParameterChanged;
    }

    private void OnCoverCheck(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this._window).Handle;
        this._covered = this._window.WindowState != WindowState.Minimized && WindowCover.IsCovered(handle);
        this.Update();
    }

    private void OnStateChanged(object? sender, EventArgs e) => this.Update();

    private void OnSystemParameterChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.ClientAreaAnimation))
        {
            this.Update();
        }
    }
}
