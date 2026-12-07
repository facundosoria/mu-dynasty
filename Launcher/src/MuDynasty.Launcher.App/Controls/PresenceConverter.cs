// <copyright file="PresenceConverter.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Windows;
using System.Windows.Data;
using MuDynasty.Launcher.App.ViewModels;

/// <summary>Collapses an element when its value says that there is nothing to show.</summary>
public sealed class PresenceConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        null or false => Visibility.Collapsed,
        string { Length: 0 } => Visibility.Collapsed,
        BarKind.None => Visibility.Collapsed,
        _ => Visibility.Visible,
    };

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
