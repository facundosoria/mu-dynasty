// <copyright file="MainWindow.xaml.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Views;

using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using MuDynasty.Launcher.App.Controls;
using MuDynasty.Launcher.App.ViewModels;

/// <summary>The main window.</summary>
[SuppressMessage("Design", "CA1001", Justification = "A window releases its parts in OnClosed.")]
public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly ILauncherSettingsStore _settingsStore;
    private readonly LauncherLinks _links;
    private readonly TimeProvider _clock;
    private readonly MotionClock _motionClock = new();
    private readonly MotionController _motion;
    private readonly IMotionTarget[] _animated;
    private readonly PanelGate _panels = new();

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    /// <param name="viewModel">The view model.</param>
    /// <param name="settingsStore">The settings of the launcher.</param>
    /// <param name="links">The pages of the footer.</param>
    /// <param name="clock">The clock of the error reports.</param>
    public MainWindow(MainViewModel viewModel, ILauncherSettingsStore settingsStore, LauncherLinks links, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(settingsStore);
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(clock);
        this._viewModel = viewModel;
        this._settingsStore = settingsStore;
        this._links = links;
        this._clock = clock;
        this.InitializeComponent();
        this.DataContext = viewModel;
        if (links.Discord is null)
        {
            this.DiscordSeparator.Visibility = Visibility.Collapsed;
            this.DiscordLink.Visibility = Visibility.Collapsed;
        }

        this._animated = [this.Scene, this.Motes, this.Logo, this.Dot, this.Bar, this.Glow];
        foreach (var target in this._animated)
        {
            this._motionClock.Add(target);
        }

        this._motion = new MotionController(this, this._motionClock);
        viewModel.PanelRequested += this.OnPanelRequested;
        this.MouseLeftButtonDown += this.OnDrag;
        this.MouseMove += (_, e) => this.Scene.PointerPosition = (e.GetPosition(this.Root).X / this.Root.Width * 2) - 1;
        this.MouseLeave += (_, _) => this.Scene.PointerPosition = 0;
    }

    /// <summary>Gets the content of the window, which a capture renders.</summary>
    public FrameworkElement Surface => this.Root;

    /// <summary>Shows or hides the veil behind a panel.</summary>
    /// <param name="visible">Whether it is shown.</param>
    public void ShowScrim(bool visible) => this.Scrim.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>
    /// Stops the live animations and shows one fixed moment, for captures.
    /// </summary>
    /// <param name="scale">The device pixels per unit of the pictures.</param>
    /// <param name="time">The moment; <see langword="null"/> shows the state without animations.</param>
    /// <param name="strike">A bolt and the progress of its strike.</param>
    public void Pose(double scale, double? time, (int Bolt, double Progress)? strike = null)
    {
        this._motion.Dispose();
        this.Scene.RenderScale = scale;
        this.Logo.RenderScale = scale;
        if (time is not { } moment)
        {
            this._motionClock.Rest();
            return;
        }

        foreach (var target in this._animated)
        {
            target.Animate(moment, 0);
        }

        if (strike is { } flash)
        {
            this.Scene.ShowStrike(flash.Bolt, flash.Progress);
        }
    }

    /// <summary>Starts the animations unless a capture posed the window.</summary>
    public void StartMotion() => this._motion.PlayerAnimations = this._settingsStore.Read().AnimationsEnabled;

    /// <inheritdoc />
    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        this._motion.Dispose();
        this._viewModel.PanelRequested -= this.OnPanelRequested;
        this._viewModel.Dispose();
    }

    /// <inheritdoc />
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        ScreenFit.Apply(this, this.Root);
    }

    private void OnDrag(object sender, MouseButtonEventArgs e)
    {
        for (var element = e.OriginalSource as DependencyObject; element is Visual; element = VisualTreeHelper.GetParent(element))
        {
            if (element is ButtonBase)
            {
                return;
            }
        }

        if (e.ButtonState == MouseButtonState.Pressed)
        {
            this.DragMove();
        }
    }

    private void OnPanelRequested(object? sender, PanelKind kind) =>
        _ = this._panels.TryRunAsync(() => this.OpenPanelAsync(kind));

    private async Task OpenPanelAsync(PanelKind kind)
    {
        ReviewViewModel? review = null;
        PanelWindow panel;
        switch (kind)
        {
            case PanelKind.Settings:
                var settings = this._viewModel.CreateSettings(this._settingsStore);
                await settings.LoadAsync().ConfigureAwait(true);
                panel = new SettingsWindow(settings);
                break;
            case PanelKind.Review:
                review = this._viewModel.CreateReview();
                panel = new ReviewWindow(review);
                break;
            default:
                panel = new DetailsWindow(this._viewModel.CreateDetails(this._clock), this._settingsStore.LogsFolder);
                break;
        }

        panel.Owner = this;
        this.ShowScrim(true);
        try
        {
            panel.ShowDialog();
        }
        finally
        {
            this.ShowScrim(false);
            review?.Dispose();
            this.StartMotion();
        }
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => this.WindowState = WindowState.Minimized;

    private void OnCloseClick(object sender, RoutedEventArgs e) => this.Close();

    private void OnWebClick(object sender, RoutedEventArgs e) => Shell.OpenPage(this._links.Web);

    private void OnDiscordClick(object sender, RoutedEventArgs e) => Shell.OpenPage(this._links.Discord);
}
