// <copyright file="SettingsWindow.xaml.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Views;

using System.Windows;
using MuDynasty.Launcher.App.Resources;
using MuDynasty.Launcher.App.ViewModels;

/// <summary>The settings panel.</summary>
public partial class SettingsWindow : PanelWindow
{
    private readonly SettingsViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="SettingsWindow"/> class.</summary>
    /// <param name="viewModel">The loaded view model.</param>
    public SettingsWindow(SettingsViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        this._viewModel = viewModel;
        this.InitializeComponent();
        this.DataContext = viewModel;
        viewModel.Saved += this.OnSaved;
    }

    /// <inheritdoc />
    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        this._viewModel.Saved -= this.OnSaved;
    }

    private void OnSaved(object? sender, EventArgs e) => this.Close();

    private void OnOpenLogsClick(object sender, RoutedEventArgs e)
    {
        if (!Shell.OpenFolder(this._viewModel.LogsFolder))
        {
            this.Notice.Text = Strings.OpenFolderFailed;
        }
    }
}
