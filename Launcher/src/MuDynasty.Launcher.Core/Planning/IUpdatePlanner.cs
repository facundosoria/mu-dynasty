// <copyright file="IUpdatePlanner.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Planning;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Scanning;
using MuDynasty.Launcher.Core.Storage;

/// <summary>Turns a scan into a plan.</summary>
public interface IUpdatePlanner
{
    /// <summary>Creates the plan.</summary>
    /// <param name="target">The target manifest.</param>
    /// <param name="current">The local index, if there is one.</param>
    /// <param name="scan">The scan against the target.</param>
    /// <returns>The plan.</returns>
    /// <remarks>Pure. ToDelete never contains files which are not in <paramref name="current"/>: extra files belong to Integrity.</remarks>
    UpdatePlan CreatePlan(VerifiedManifest target, LocalIndex? current, ScanReport scan);
}
