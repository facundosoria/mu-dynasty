// <copyright file="ReviewItem.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

using MuDynasty.Launcher.Core.Integrity;

/// <summary>One row of the review panel.</summary>
/// <param name="Title">The file or program.</param>
/// <param name="Tag">How serious it is.</param>
/// <param name="Why">The explanation.</param>
/// <param name="IsWarning">Whether it does not block playing.</param>
/// <param name="Finding">The extra file which can be deleted; <see langword="null"/> when the launcher cannot delete it.</param>
/// <param name="DeleteName">The accessible name of the delete button.</param>
public sealed record ReviewItem(string Title, string Tag, string Why, bool IsWarning, ExtraFileFinding? Finding, string DeleteName)
{
    /// <summary>Gets a value indicating whether the row has a delete button.</summary>
    public bool CanDelete => this.Finding is not null;

    /// <summary>Gets the row as screen readers announce it.</summary>
    /// <returns>The text of the row.</returns>
    public override string ToString() => $"{this.Title}, {this.Tag}. {this.Why}";
}
