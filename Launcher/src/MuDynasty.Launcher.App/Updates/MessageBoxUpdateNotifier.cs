// <copyright file="MessageBoxUpdateNotifier.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

using System.Diagnostics.CodeAnalysis;
using System.Windows;
using MuDynasty.Launcher.App.Resources;

/// <summary>A message box over the window.</summary>
internal sealed class MessageBoxUpdateNotifier : IUpdateNotifier
{
    /// <inheritdoc />
    [SuppressMessage("Usage", "VSTHRD001", Justification = "A WPF dispatcher; there is no joinable task factory.")]
    public void Notify(string message)
    {
        var application = Application.Current;
        application?.Dispatcher.Invoke(() =>
        {
            if (application.MainWindow is { IsLoaded: true } window)
            {
                MessageBox.Show(window, message, Strings.LauncherName, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        });
    }
}
