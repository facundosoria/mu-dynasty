// <copyright file="ApplyStep.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Apply;

/// <summary>A step of an apply or of its recovery.</summary>
internal enum ApplyStep
{
    /// <summary>The journal starts.</summary>
    Begin,

    /// <summary>A game file moves to the backup folder before it is replaced.</summary>
    Backup,

    /// <summary>A staged file moves into the game folder.</summary>
    Place,

    /// <summary>A file of the previous version moves to the backup folder.</summary>
    Delete,

    /// <summary>All files are in place.</summary>
    Commit,

    /// <summary>The new local index is saved.</summary>
    IndexSaved,

    /// <summary>The backups and staged files are removed.</summary>
    Cleanup,

    /// <summary>The apply is complete.</summary>
    End,

    /// <summary>The journal is removed.</summary>
    CloseJournal,

    /// <summary>Recovery removes a file which was placed.</summary>
    UndoPlace,

    /// <summary>Recovery restores a file from the backup folder.</summary>
    UndoBackup,
}
