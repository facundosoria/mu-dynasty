// <copyright file="BarKind.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

/// <summary>How the progress bar looks.</summary>
public enum BarKind
{
    /// <summary>No bar.</summary>
    None,

    /// <summary>Work of unknown length.</summary>
    Indeterminate,

    /// <summary>A running progress.</summary>
    Progress,

    /// <summary>A progress which waits.</summary>
    Paused,

    /// <summary>Everything is done.</summary>
    Full,
}
