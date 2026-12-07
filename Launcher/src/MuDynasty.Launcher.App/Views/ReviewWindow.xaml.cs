// <copyright file="ReviewWindow.xaml.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Views;

using System.Windows.Input;
using MuDynasty.Launcher.App.ViewModels;

/// <summary>The review panel.</summary>
public partial class ReviewWindow : PanelWindow
{
    private readonly ReviewViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="ReviewWindow"/> class.</summary>
    /// <param name="viewModel">The view model.</param>
    public ReviewWindow(ReviewViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        this._viewModel = viewModel;
        this.InitializeComponent();
        this.DataContext = viewModel;
    }

    /// <inheritdoc />
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        // Escape answers the open question first, and only then closes the panel.
        if (e.Key == Key.Escape && this._viewModel.IsConfirming)
        {
            this._viewModel.CancelDeleteCommand.Execute(null);
            e.Handled = true;
        }

        base.OnPreviewKeyDown(e);
    }
}
