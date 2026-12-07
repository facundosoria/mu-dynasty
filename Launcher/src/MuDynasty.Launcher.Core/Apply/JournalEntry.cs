// <copyright file="JournalEntry.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Apply;

using MuDynasty.Launcher.Core.Storage;

/// <summary>One line of the apply journal. It is on disk before the step which it names happens.</summary>
/// <param name="Step">The step.</param>
/// <param name="Sequence">The target sequence, for <see cref="ApplyStep.Begin"/>.</param>
/// <param name="Path">The manifest path, for a step of one file.</param>
/// <param name="Sha256">The staged content, for <see cref="ApplyStep.Place"/>.</param>
/// <param name="Index">The new local index, for <see cref="ApplyStep.Commit"/>, so that recovery can save it.</param>
internal sealed record JournalEntry(
    ApplyStep Step,
    long? Sequence = null,
    string? Path = null,
    string? Sha256 = null,
    LocalIndexDocument? Index = null);
