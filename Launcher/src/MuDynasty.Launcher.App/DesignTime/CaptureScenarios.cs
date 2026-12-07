// <copyright file="CaptureScenarios.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.DesignTime;

using MuDynasty.Launcher.App.ViewModels;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>The pictures of the capture mode: every phase, the panels and some moments of the animations.</summary>
public static class CaptureScenarios
{
    /// <summary>Gets all pictures.</summary>
    /// <returns>The scenarios.</returns>
    public static IReadOnlyList<CaptureScenario> All()
    {
        // The phases come first, numbered in the order of the enumeration.
        var scenarios = Enum.GetValues<LauncherPhase>()
            .Select(phase => new CaptureScenario(FileName((int)phase + 1, phase.ToString()), DemoScenarios.For(phase)))
            .ToList();

        var ready = DemoScenarios.For(LauncherPhase.Ready);
        var blocked = DemoScenarios.For(LauncherPhase.BlockedByExtraFiles);
        CaptureScenario[] extras =
        [
            new("Maintenance", ready with { Server = new ServerStatus(ServerAvailability.Maintenance, null) }),
            new("Offline", ready with { Server = new ServerStatus(ServerAvailability.Offline, null) }),
            new("Repaired", ready with { RepairedFiles = 3 }),
            new("PanelSettings", ready) { Panel = PanelKind.Settings },
            new("PanelReview", blocked) { Panel = PanelKind.Review },
            new("PanelReviewConfirm", blocked) { Panel = PanelKind.Review, Confirming = true },
            new("PanelReviewProcesses", DemoScenarios.For(LauncherPhase.BlockedByProcess)) { Panel = PanelKind.Review },
            new("PanelDetails", DemoScenarios.For(LauncherPhase.Error)) { Panel = PanelKind.Details },
            new("MotionOff", ready) { Time = null },
            new("Entrance0300", ready) { Time = 0.3 },
            new("Entrance0800", ready) { Time = 0.8 },
            new("Sheen", ready) { Time = 3.3 },
            new("LightningRight", ready) { Strike = (1, 0.08) },
            new("LightningLeft", ready) { Strike = (0, 0.08) },
            new("PanelReviewCaseSensitive", blocked with { ExtraFiles = DemoScenarios.CaseSensitiveFiles })
            {
                Panel = PanelKind.Review,
            },
        ];
        var phases = scenarios.Count;
        scenarios.AddRange(extras
            .Select((scenario, index) => scenario with { Name = FileName(phases + index + 1, scenario.Name) })
            .ToList());
        return scenarios;
    }

    private static string FileName(int number, string name) =>
        number.ToString("00", CultureInfo.InvariantCulture) + "-" + name;
}
