// <copyright file="ScreenFit.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Views;

using System.Windows;
using System.Windows.Media;

/// <summary>Shrinks a window which does not fit the screen, e.g. 560 units on 1366 × 768 at 150 %.</summary>
internal static class ScreenFit
{
    /// <summary>Scales the content down when the work area is smaller than it.</summary>
    /// <param name="window">The window.</param>
    /// <param name="content">The content with a fixed size.</param>
    internal static void Apply(Window window, FrameworkElement content)
    {
        var area = SystemParameters.WorkArea;
        var scale = Math.Min(1, Math.Min(area.Width / content.Width, area.Height / content.Height));
        if (scale < 1)
        {
            content.LayoutTransform = new ScaleTransform(scale, scale);
            window.Left = area.Left + ((area.Width - (content.Width * scale)) / 2);
            window.Top = area.Top + ((area.Height - (content.Height * scale)) / 2);
        }
    }
}
