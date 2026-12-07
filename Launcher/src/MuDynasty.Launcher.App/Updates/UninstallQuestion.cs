// <copyright file="UninstallQuestion.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

using System.Windows;
using MuDynasty.Launcher.App.Resources;
using MuDynasty.Launcher.App.Settings;
using MuDynasty.Launcher.App.ViewModels;

/// <summary>The question of the uninstaller, with "No" selected and as the answer of silence.</summary>
internal static class UninstallQuestion
{
    // Velopack ends the hook after 30 seconds; the rest of the time is for removing the folder.
    private static readonly TimeSpan AnswerTime = TimeSpan.FromSeconds(20);

    /// <summary>Asks whether the data folder is removed too.</summary>
    /// <param name="dataFolder">The folder.</param>
    /// <returns><see langword="true"/> only after a yes within the time.</returns>
    public static bool Ask(string dataFolder)
    {
        var text = SpanishFormat.Fill(Strings.UninstallQuestion, PlayerPaths.Shorten(dataFolder));
        var answer = MessageBoxResult.No;
        var box = new Thread(() => answer = Show(text))
        {
            // The process ends after the hook, together with a box which nobody answered.
            IsBackground = true,
        };
        box.SetApartmentState(ApartmentState.STA);
        box.Start();
        return box.Join(AnswerTime) && answer == MessageBoxResult.Yes;
    }

    private static MessageBoxResult Show(string text)
    {
        // The uninstaller has no window; an owner which stays on top keeps the question in front.
        var owner = new Window
        {
            Title = Strings.UninstallTitle,
            Width = 0,
            Height = 0,
            WindowStyle = WindowStyle.None,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Topmost = true,
        };
        owner.Show();
        owner.Activate();
        try
        {
            return MessageBox.Show(
                owner, text, Strings.UninstallTitle, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
        }
        finally
        {
            owner.Close();
        }
    }
}
