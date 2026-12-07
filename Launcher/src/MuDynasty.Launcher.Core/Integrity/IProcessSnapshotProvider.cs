// <copyright file="IProcessSnapshotProvider.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

/// <summary>Lists the running processes.</summary>
public interface IProcessSnapshotProvider
{
    /// <summary>Captures the running processes.</summary>
    /// <returns>The processes.</returns>
    IReadOnlyList<RunningProcessInfo> Capture();
}
