// <copyright file="CaptureScenario.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.DesignTime;

using MuDynasty.Launcher.App.ViewModels;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>One picture of the capture mode.</summary>
/// <param name="Name">The file name without extension.</param>
/// <param name="Snapshot">What the window shows.</param>
public sealed record CaptureScenario(string Name, LauncherSnapshot Snapshot)
{
    /// <summary>The moment which most pictures show: after the entrance, without a reflection or a strike.</summary>
    public const double SettledTime = 8;

    /// <summary>Gets the moment of the animations; <see langword="null"/> shows them switched off.</summary>
    public double? Time { get; init; } = SettledTime;

    /// <summary>Gets the strike which is shown.</summary>
    public (int Bolt, double Progress)? Strike { get; init; }

    /// <summary>Gets the panel which is open.</summary>
    public PanelKind? Panel { get; init; }

    /// <summary>Gets a value indicating whether the review panel asks to confirm a deletion.</summary>
    public bool Confirming { get; init; }
}
