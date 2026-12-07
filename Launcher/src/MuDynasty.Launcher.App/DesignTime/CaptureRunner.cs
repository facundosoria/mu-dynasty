// <copyright file="CaptureRunner.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.DesignTime;

using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MuDynasty.Launcher.App.ViewModels;
using MuDynasty.Launcher.App.Views;

/// <summary>Writes one PNG per scenario, without any interaction.</summary>
public static class CaptureRunner
{
    private const double BaseDpi = 96;

    // Far outside of every screen: the windows are laid out and rendered but never seen.
    private const double Offscreen = -32000;

    /// <summary>Writes the pictures.</summary>
    /// <param name="folder">The folder, which is created if needed.</param>
    /// <param name="scale">The device pixels per unit.</param>
    /// <returns>The task.</returns>
    public static async Task RunAsync(string folder, double scale)
    {
        Directory.CreateDirectory(folder);
        var clock = new FixedClock(new DateTimeOffset(2026, 11, 30, 21, 14, 7, TimeSpan.Zero));
        foreach (var scenario in CaptureScenarios.All())
        {
            var picture = await RenderAsync(scenario, scale, clock).ConfigureAwait(true);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(picture));
            using var file = File.Create(Path.Combine(folder, scenario.Name + ".png"));
            encoder.Save(file);
        }
    }

    [SuppressMessage("Usage", "VSTHRD001", Justification = "Waits until WPF finished layout and bindings.")]
    private static async Task<BitmapSource> RenderAsync(CaptureScenario scenario, double scale, TimeProvider clock)
    {
        using var workflow = new FakeLauncherWorkflow();
        workflow.Show(scenario.Snapshot);
        var dispatcher = new DispatcherUiDispatcher(Dispatcher.CurrentDispatcher);
        var viewModel = new MainViewModel(workflow, new FakeGameConfigStore(), dispatcher);
        var settings = new FakeLauncherSettingsStore();
        var window = new MainWindow(viewModel, settings, new LauncherLinks(null, null), clock);
        Window? panel = null;
        ReviewViewModel? review = null;
        try
        {
            Hide(window);
            window.Show();
            window.Surface.LayoutTransform = Transform.Identity;
            window.Pose(scale, scenario.Time, scenario.Strike);
            window.ShowScrim(scenario.Panel is not null);

            PanelWindow? content = null;
            switch (scenario.Panel)
            {
                case PanelKind.Settings:
                    var model = viewModel.CreateSettings(settings);
                    await model.LoadAsync().ConfigureAwait(true);
                    content = new SettingsWindow(model);
                    break;
                case PanelKind.Review:
                    review = viewModel.CreateReview();
                    if (scenario.Confirming)
                    {
                        review.DeleteCommand.Execute(review.Items[0]);
                    }

                    content = new ReviewWindow(review);
                    break;
                case PanelKind.Details:
                    content = new DetailsWindow(viewModel.CreateDetails(clock), settings.LogsFolder);
                    break;
                default:
                    break;
            }

            if (content is not null)
            {
                panel = content;
                Hide(content);
                content.Show();
            }

            await Dispatcher.CurrentDispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
            return Render(window.Surface, content?.Surface, scale);
        }
        finally
        {
            panel?.Close();
            window.Close();
            review?.Dispose();
        }
    }

    private static void Hide(Window window)
    {
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = Offscreen;
        window.Top = Offscreen;
        window.ShowInTaskbar = false;
        window.ShowActivated = false;
    }

    private static RenderTargetBitmap Render(FrameworkElement main, FrameworkElement? panel, double scale)
    {
        var bitmap = new RenderTargetBitmap(
            (int)Math.Round(main.ActualWidth * scale),
            (int)Math.Round(main.ActualHeight * scale),
            BaseDpi * scale,
            BaseDpi * scale,
            PixelFormats.Pbgra32);
        bitmap.Render(main);
        if (panel is not null)
        {
            panel.LayoutTransform = Transform.Identity;
            panel.UpdateLayout();
            var size = new Size(panel.ActualWidth, panel.ActualHeight);
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                var brush = new VisualBrush(panel)
                {
                    ViewboxUnits = BrushMappingMode.Absolute,
                    Viewbox = new Rect(size),
                };
                var position = new Point((main.ActualWidth - size.Width) / 2, (main.ActualHeight - size.Height) / 2);
                context.DrawRectangle(brush, null, new Rect(position, size));
            }

            bitmap.Render(visual);
        }

        return bitmap;
    }
}
