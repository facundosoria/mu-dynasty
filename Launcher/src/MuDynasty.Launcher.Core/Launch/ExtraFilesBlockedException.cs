// <copyright file="ExtraFilesBlockedException.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Launch;

using MuDynasty.Launcher.Core.Integrity;

/// <summary>The game folder holds a file which blocks the game, so nothing is started.</summary>
public sealed class ExtraFilesBlockedException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="ExtraFilesBlockedException"/> class.</summary>
    /// <param name="findings">The findings of the inspection which blocked the start.</param>
    public ExtraFilesBlockedException(IReadOnlyList<ExtraFileFinding> findings)
        : base("The game folder holds files which block the game.")
    {
        this.Findings = findings;
    }

    /// <summary>Gets the findings of the inspection which blocked the start.</summary>
    public IReadOnlyList<ExtraFileFinding> Findings { get; }
}
