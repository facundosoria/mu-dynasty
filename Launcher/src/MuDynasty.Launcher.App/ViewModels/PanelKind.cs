// <copyright file="PanelKind.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

/// <summary>The panels which open over the main window.</summary>
public enum PanelKind
{
    /// <summary>The settings.</summary>
    Settings,

    /// <summary>The extra files and blocked programs.</summary>
    Review,

    /// <summary>The details of an error.</summary>
    Details,
}
