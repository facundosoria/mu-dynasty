// <copyright file="Snapshots.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.ViewModels;

using MuDynasty.Launcher.App.ViewModels;

/// <summary>Helpers of the view model tests.</summary>
internal static class Snapshots
{
    /// <summary>Gets a dispatcher which runs everything at once.</summary>
    internal static IUiDispatcher Immediate { get; } = new ImmediateDispatcher();

    private sealed class ImmediateDispatcher : IUiDispatcher
    {
        public void Post(Action action) => action();
    }
}
