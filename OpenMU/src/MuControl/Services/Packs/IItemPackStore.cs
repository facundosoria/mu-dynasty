// <copyright file="IItemPackStore.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

using MUnique.OpenMU.MuControl.Models;

namespace MUnique.OpenMU.MuControl.Services.Packs;

/// <summary>
/// Durable storage for saved item packs.
/// </summary>
public interface IItemPackStore
{
    /// <summary>
    /// Lists every saved pack, ordered by name.
    /// </summary>
    ValueTask<IReadOnlyList<ItemPackDto>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a single pack by id.
    /// </summary>
    ValueTask<ItemPackDto?> GetAsync(Guid packId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a pack, assigning a new id if it doesn't have one yet.
    /// </summary>
    ValueTask<ItemPackDto> SaveAsync(ItemPackDto pack, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a pack. Returns <c>false</c> if it didn't exist.
    /// </summary>
    ValueTask<bool> DeleteAsync(Guid packId, CancellationToken cancellationToken = default);
}
