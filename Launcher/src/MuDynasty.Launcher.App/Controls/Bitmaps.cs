// <copyright file="Bitmaps.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

/// <summary>Renders vector art once into frozen images, so that a frame only moves and fades pictures.</summary>
public static class Bitmaps
{
    private const double BaseDpi = 96;

    /// <summary>Renders the part of a drawing which a view box selects.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <param name="viewBox">The part in drawing units; one unit is one device independent pixel.</param>
    /// <param name="scale">The device pixels per unit.</param>
    /// <returns>The image.</returns>
    public static BitmapSource Render(Drawing drawing, Rect viewBox, double scale)
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.PushTransform(new TranslateTransform(-viewBox.X, -viewBox.Y));
            context.PushClip(new RectangleGeometry(viewBox));
            context.DrawDrawing(drawing);
            context.Pop();
            context.Pop();
        }

        return Capture(visual, viewBox.Size, scale);
    }

    /// <summary>Renders a blurred, filled shape. The blur runs once here and never in the window.</summary>
    /// <param name="geometry">The shape, in the coordinates of the image.</param>
    /// <param name="fill">The fill.</param>
    /// <param name="radius">The blur radius.</param>
    /// <param name="size">The size of the image.</param>
    /// <param name="scale">The device pixels per unit.</param>
    /// <returns>The image.</returns>
    public static BitmapSource Blurred(Geometry geometry, Brush fill, double radius, Size size, double scale)
    {
        var path = new Path
        {
            Data = geometry,
            Fill = fill,
            Effect = new BlurEffect { Radius = radius, RenderingBias = RenderingBias.Quality },
        };
        path.Measure(size);
        path.Arrange(new Rect(size));
        return Capture(path, size, scale);
    }

    private static RenderTargetBitmap Capture(Visual visual, Size size, double scale)
    {
        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(size.Width * scale),
            (int)Math.Ceiling(size.Height * scale),
            BaseDpi * scale,
            BaseDpi * scale,
            PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }
}
