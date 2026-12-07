// <copyright file="Tokens.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Windows;
using System.Windows.Media;

/// <summary>Reads the tokens of Themes/Umbra.xaml from code.</summary>
public static class Tokens
{
    /// <summary>Gets a brush.</summary>
    /// <param name="key">The resource key.</param>
    /// <returns>The brush.</returns>
    public static Brush Brush(string key) => Get<Brush>(key);

    /// <summary>Gets a color.</summary>
    /// <param name="key">The resource key.</param>
    /// <returns>The color.</returns>
    public static Color Color(string key) => Get<Color>(key);

    /// <summary>Gets the seconds of a duration token.</summary>
    /// <param name="name">The name below Umbra.Duration.</param>
    /// <returns>The seconds.</returns>
    public static double Seconds(string name) => Get<Duration>("Umbra.Duration." + name).TimeSpan.TotalSeconds;

    /// <summary>Gets any token.</summary>
    /// <typeparam name="T">The type of the token.</typeparam>
    /// <param name="key">The resource key.</param>
    /// <returns>The token.</returns>
    public static T Get<T>(string key) => (T)Application.Current.FindResource(key);
}
