// <copyright file="PrimaryAction.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Workflow;

/// <summary>What the main button does.</summary>
public enum PrimaryAction
{
    /// <summary>The button is disabled; its label comes from the phase.</summary>
    None,

    /// <summary>Install the game.</summary>
    Install,

    /// <summary>Pause the download.</summary>
    Pause,

    /// <summary>Resume the download.</summary>
    Resume,

    /// <summary>Update the game.</summary>
    Update,

    /// <summary>Start the game.</summary>
    Play,

    /// <summary>Review what blocks playing.</summary>
    Review,

    /// <summary>Update the launcher.</summary>
    UpdateLauncher,

    /// <summary>Try again.</summary>
    Retry,
}
