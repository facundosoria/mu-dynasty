// <copyright file="IQuarantine.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

using MuDynasty.Launcher.Core.Storage;

/// <summary>Keeps dangerous files outside of the game folder.</summary>
public interface IQuarantine
{
    /// <summary>Moves a file (or removes a stream / reparse point) out of the game folder into state\quarantine\&lt;id&gt;\.</summary>
    /// <param name="layout">The installation.</param>
    /// <param name="finding">The extra file.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The new entry.</returns>
    ValueTask<QuarantineEntry> IsolateAsync(InstallLayout layout, ExtraFileFinding finding, CancellationToken cancellationToken);

    /// <summary>Lists the isolated files.</summary>
    /// <param name="layout">The installation.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The entries.</returns>
    ValueTask<IReadOnlyList<QuarantineEntry>> ListAsync(InstallLayout layout, CancellationToken cancellationToken);

    /// <summary>Deletes an isolated file.</summary>
    /// <param name="layout">The installation.</param>
    /// <param name="entry">The entry.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    ValueTask DeleteAsync(InstallLayout layout, QuarantineEntry entry, CancellationToken cancellationToken);
}
