// <copyright file="ExtraFileAction.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

/// <summary>What happens with an extra file.</summary>
public enum ExtraFileAction
{
    /// <summary>Nothing.</summary>
    Ignore,

    /// <summary>The player is told.</summary>
    Warn,

    /// <summary>The file is moved to quarantine.</summary>
    Quarantine,

    /// <summary>Playing is blocked.</summary>
    Block,
}
