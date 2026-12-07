// <copyright file="DetailsWindow.xaml.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Views;

using System.Runtime.InteropServices;
using System.Windows;
using MuDynasty.Launcher.App.Resources;
using MuDynasty.Launcher.App.ViewModels;

/// <summary>The details of an error.</summary>
public partial class DetailsWindow : PanelWindow
{
    private readonly DetailsViewModel _viewModel;
    private readonly string _logsFolder;

    /// <summary>Initializes a new instance of the <see cref="DetailsWindow"/> class.</summary>
    /// <param name="viewModel">The view model.</param>
    /// <param name="logsFolder">The folder of the log files.</param>
    public DetailsWindow(DetailsViewModel viewModel, string logsFolder)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(logsFolder);
        this._viewModel = viewModel;
        this._logsFolder = logsFolder;
        this.InitializeComponent();
        this.DataContext = viewModel;
    }

    private void OnOpenLogsClick(object sender, RoutedEventArgs e)
    {
        if (!Shell.OpenFolder(this._logsFolder))
        {
            this.Notice.Text = Strings.OpenFolderFailed;
        }
    }

    private void OnCopyClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(this._viewModel.Report);
            this.Notice.Text = Strings.DetailsCopied;
        }
        catch (COMException)
        {
            // Another program holds the clipboard.
            this.Notice.Text = Strings.DetailsCopyFailed;
        }
    }
}
