// <copyright file="PanelGate.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

/// <summary>Lets one panel at a time open, from the moment it starts loading until it closes.</summary>
public sealed class PanelGate
{
    private bool _busy;

    /// <summary>Runs the opening of a panel unless another one is loading or open. Used on one thread.</summary>
    /// <param name="open">Loads, shows and closes the panel.</param>
    /// <returns>Whether it ran.</returns>
    public async Task<bool> TryRunAsync(Func<Task> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        if (this._busy)
        {
            return false;
        }

        this._busy = true;
        try
        {
            await open().ConfigureAwait(true);
            return true;
        }
        finally
        {
            this._busy = false;
        }
    }
}
