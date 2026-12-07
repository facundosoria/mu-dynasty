// <copyright file="WorkflowStage.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Workflow;

/// <summary>The step of the workflow which runs, to explain its failure.</summary>
internal enum WorkflowStage
{
    /// <summary>The recovery of an interrupted apply.</summary>
    Recover,

    /// <summary>Getting the manifest.</summary>
    Fetch,

    /// <summary>The comparison of the files.</summary>
    Scan,

    /// <summary>The search for extra files and blocked programs, and their removal.</summary>
    Integrity,

    /// <summary>The download.</summary>
    Download,

    /// <summary>Moving the new files into the game folder.</summary>
    Apply,

    /// <summary>Writing the configuration and starting the game.</summary>
    Launch,
}
