// <copyright file="PhaseSelectorWindow.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.DesignTime;

using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

/// <summary>The hidden selector of the demo mode (F2).</summary>
internal sealed class PhaseSelectorWindow : Window
{
    private const double SelectorWidth = 260;
    private const double SelectorHeight = 560;

    /// <summary>Initializes a new instance of the <see cref="PhaseSelectorWindow"/> class.</summary>
    /// <param name="workflow">The engine of the demo.</param>
    public PhaseSelectorWindow(FakeLauncherWorkflow workflow)
    {
        // A developer tool in English with the plain look of Windows; players never see it.
        this.Title = "Demo phases";
        this.Width = SelectorWidth;
        this.Height = SelectorHeight;
        var list = new ListBox
        {
            ItemsSource = CaptureScenarios.All().Where(scenario => scenario.Panel is null && scenario.Strike is null).ToList(),
            DisplayMemberPath = nameof(CaptureScenario.Name),
        };
        AutomationProperties.SetName(list, this.Title);
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedItem is CaptureScenario scenario)
            {
                workflow.Show(scenario.Snapshot);
            }
        };
        this.Content = list;
        this.PreviewKeyDown += (_, e) =>
        {
            if (e.Key is Key.Escape or Key.F2)
            {
                this.Close();
            }
        };
    }
}
