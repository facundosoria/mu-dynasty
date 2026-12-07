// <copyright file="PanelWindow.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Views;

using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

/// <summary>The base of the settings, review and details windows.</summary>
public class PanelWindow : Window
{
    /// <summary>Initializes a new instance of the <see cref="PanelWindow"/> class.</summary>
    public PanelWindow()
    {
        this.WindowStyle = WindowStyle.None;
        this.AllowsTransparency = true;
        this.Background = Brushes.Transparent;
        this.ResizeMode = ResizeMode.NoResize;
        this.SizeToContent = SizeToContent.WidthAndHeight;
        this.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        this.ShowInTaskbar = false;
        this.SetResourceReference(StyleProperty, "Umbra.PanelWindow");
        this.CommandBindings.Add(new CommandBinding(ApplicationCommands.Close, (_, _) => this.Close()));
        this.InputBindings.Add(new KeyBinding(ApplicationCommands.Close, Key.Escape, ModifierKeys.None));
        this.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState == MouseButtonState.Pressed && e.OriginalSource is System.Windows.Shapes.Shape or Controls.CutCornerBorder or System.Windows.Controls.Panel)
            {
                this.DragMove();
            }
        };
    }

    /// <summary>Gets the content of the window with its frame, which a capture renders.</summary>
    public FrameworkElement? Surface => VisualTreeHelper.GetChildrenCount(this) > 0
        ? VisualTreeHelper.GetChild(this, 0) as FrameworkElement
        : null;

    /// <inheritdoc />
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        if (this.Surface is { } surface)
        {
            ScreenFit.Apply(this, surface);
        }
    }
}
