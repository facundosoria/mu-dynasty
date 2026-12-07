// <copyright file="DetailsViewModel.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

using MuDynasty.Launcher.App.Resources;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>The details of an error, which the player can copy.</summary>
public sealed class DetailsViewModel
{
    private const int LabelWidth = 11;

    /// <summary>Initializes a new instance of the <see cref="DetailsViewModel"/> class.</summary>
    /// <param name="snapshot">The snapshot with the error.</param>
    /// <param name="clock">The clock for the date of the report.</param>
    public DetailsViewModel(LauncherSnapshot snapshot, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(clock);
        var code = snapshot.Message?.Code ?? LauncherErrorCode.Unexpected;
        this.Lead = ErrorTexts.For(code);

        var report = new StringBuilder();
        Append(report, Strings.DetailsCode, code.ToString());
        Append(report, Strings.DetailsVersion, snapshot.ClientVersion);
        Append(report, Strings.DetailsLauncher, snapshot.LauncherVersion);
        Append(report, Strings.DetailsArgument, snapshot.Message?.Argument);
        Append(report, Strings.DetailsDetail, snapshot.Message?.LogDetail);
        Append(report, Strings.DetailsDate, clock.GetLocalNow().ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture));
        this.Report = report.ToString().TrimEnd();
    }

    /// <summary>Gets the explanation for the player.</summary>
    public string Lead { get; }

    /// <summary>Gets the report with one value per line.</summary>
    public string Report { get; }

    private static void Append(StringBuilder report, string label, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            report.Append(label.PadRight(LabelWidth)).AppendLine(value);
        }
    }
}
