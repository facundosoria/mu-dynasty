// <copyright file="FileState.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Scanning;

/// <summary>The state of an installed file.</summary>
public enum FileState
{
    /// <summary>The file matches the manifest.</summary>
    Ok,

    /// <summary>The file does not exist.</summary>
    Missing,

    /// <summary>The file differs from the manifest.</summary>
    Modified,
}
