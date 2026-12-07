// <copyright file="MainState.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

using MuDynasty.Launcher.Core.Launch;

/// <summary>Everything the main window shows for one snapshot, already as texts.</summary>
public sealed record MainState
{
    /// <summary>Gets the label of the main button.</summary>
    public required string ButtonText { get; init; }

    /// <summary>Gets the second line of the main button, e.g. the download size.</summary>
    public string? ButtonSubText { get; init; }

    /// <summary>Gets a value indicating whether the main button can be used.</summary>
    public bool ButtonEnabled { get; init; }

    /// <summary>Gets a value indicating whether the label needs the smaller size.</summary>
    public bool ButtonLong { get; init; }

    /// <summary>Gets the look of the progress bar.</summary>
    public BarKind Bar { get; init; }

    /// <summary>Gets the progress from 0 to 1.</summary>
    public double BarValue { get; init; }

    /// <summary>Gets the text below the bar.</summary>
    public string? ProgressText { get; init; }

    /// <summary>Gets the percentage beside the progress text.</summary>
    public string? PercentText { get; init; }

    /// <summary>Gets the message in rose which replaces the progress.</summary>
    public string? Message { get; init; }

    /// <summary>Gets a value indicating whether the details of the message can be opened.</summary>
    public bool HasDetails { get; init; }

    /// <summary>Gets the state of the server.</summary>
    public ServerAvailability Server { get; init; }

    /// <summary>Gets the text of the server state.</summary>
    public required string ServerText { get; init; }

    /// <summary>Gets the number of players with its separator, if known.</summary>
    public string? PlayersText { get; init; }

    /// <summary>Gets the client and launcher versions.</summary>
    public required string VersionsText { get; init; }

    /// <summary>Gets a value indicating whether the repair link can be used.</summary>
    public bool RepairEnabled { get; init; }
}
