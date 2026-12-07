// <copyright file="LauncherUpdateDecision.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.SelfUpdate;

/// <summary>Whether a launcher update is applied.</summary>
public enum LauncherUpdateDecision
{
    /// <summary>The launcher is current.</summary>
    UpToDate,

    /// <summary>The update is the one the manifest names.</summary>
    Apply,

    /// <summary>The manifest has no launcher block.</summary>
    RejectedNotInManifest,

    /// <summary>The version differs from the manifest.</summary>
    RejectedVersionMismatch,

    /// <summary>The package differs from the manifest.</summary>
    RejectedHashMismatch,
}
