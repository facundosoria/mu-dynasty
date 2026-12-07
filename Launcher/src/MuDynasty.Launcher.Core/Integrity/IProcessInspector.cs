// <copyright file="IProcessInspector.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>Finds blocked processes.</summary>
public interface IProcessInspector
{
    /// <summary>Finds the running processes which match a rule.</summary>
    /// <param name="rules">The rules.</param>
    /// <returns>The blocked processes.</returns>
    /// <remarks>Image: case-insensitive exact file name. WindowTitle: case-insensitive "contains".</remarks>
    IReadOnlyList<BlockedProcess> FindBlocked(IReadOnlyList<ProcessRule> rules);
}
