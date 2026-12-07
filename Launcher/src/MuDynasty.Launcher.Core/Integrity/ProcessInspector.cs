// <copyright file="ProcessInspector.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>Compares the running processes with the signed blocklist.</summary>
internal sealed class ProcessInspector : IProcessInspector
{
    private readonly IProcessSnapshotProvider _snapshots;

    /// <summary>Initializes a new instance of the <see cref="ProcessInspector"/> class.</summary>
    /// <param name="snapshots">The source of the running processes.</param>
    public ProcessInspector(IProcessSnapshotProvider snapshots)
    {
        this._snapshots = snapshots;
    }

    /// <inheritdoc />
    /// <remarks>A process is reported once, with the first rule which it matches.</remarks>
    public IReadOnlyList<BlockedProcess> FindBlocked(IReadOnlyList<ProcessRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var blocked = new List<BlockedProcess>();
        if (rules.Count == 0)
        {
            return blocked;
        }

        foreach (var process in this._snapshots.Capture())
        {
            if (rules.FirstOrDefault(rule => Matches(rule, process)) is { } match)
            {
                blocked.Add(new BlockedProcess(process, match));
            }
        }

        return blocked;
    }

    // An empty value of a rule matches nothing, never everything.
    private static bool Matches(ProcessRule rule, RunningProcessInfo process)
        => (!string.IsNullOrEmpty(rule.Image)
                && string.Equals(rule.Image, process.ImageName, StringComparison.OrdinalIgnoreCase))
            || (!string.IsNullOrEmpty(rule.WindowTitle)
                && process.MainWindowTitle is { } title
                && title.Contains(rule.WindowTitle, StringComparison.OrdinalIgnoreCase));
}
