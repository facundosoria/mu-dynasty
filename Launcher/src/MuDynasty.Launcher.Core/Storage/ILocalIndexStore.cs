// <copyright file="ILocalIndexStore.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

/// <summary>Persists the local index.</summary>
public interface ILocalIndexStore
{
    /// <summary>Loads the index.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The index; <see langword="null"/> if it is missing or unreadable, which calls for a full scan.</returns>
    ValueTask<LocalIndex?> LoadAsync(CancellationToken cancellationToken);

    /// <summary>Saves the index through a temporary file and an atomic replace.</summary>
    /// <param name="index">The index.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    ValueTask SaveAsync(LocalIndex index, CancellationToken cancellationToken);
}
