// <copyright file="DispatcherUiDispatcher.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

using System.Diagnostics.CodeAnalysis;
using System.Windows.Threading;

/// <summary>The <see cref="IUiDispatcher"/> of a WPF <see cref="Dispatcher"/>.</summary>
public sealed class DispatcherUiDispatcher : IUiDispatcher
{
    private readonly Dispatcher _dispatcher;

    /// <summary>Initializes a new instance of the <see cref="DispatcherUiDispatcher"/> class.</summary>
    /// <param name="dispatcher">The dispatcher of the user interface thread.</param>
    public DispatcherUiDispatcher(Dispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        this._dispatcher = dispatcher;
    }

    /// <inheritdoc />
    [SuppressMessage("Usage", "VSTHRD001", Justification = "This is the single place which marshals to the WPF thread.")]
    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (this._dispatcher.CheckAccess())
        {
            action();
            return;
        }

        _ = this._dispatcher.BeginInvoke(action);
    }
}
