// <copyright file="JournalRecovery.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Apply;

/// <summary>What the recovery of the apply journal did.</summary>
public enum JournalRecovery
{
    /// <summary>There was no unfinished apply.</summary>
    NothingToDo,

    /// <summary>A committed apply was completed.</summary>
    RolledForward,

    /// <summary>An uncommitted apply was undone.</summary>
    RolledBack,
}
