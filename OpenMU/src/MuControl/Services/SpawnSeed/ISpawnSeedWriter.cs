// <copyright file="ISpawnSeedWriter.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.MuControl.Services.SpawnSeed;

/// <summary>
/// Keeps the committed spawn-seed JSON file (used by teammates to apply the same spot layout to their
/// own database) in sync with whatever spots currently exist on the
/// watched maps, by re-reading them from the runtime bridge after a spawn-area mutation succeeds.
/// </summary>
public interface ISpawnSeedWriter
{
    /// <summary>
    /// Re-fetches every watched map's spawn areas and rewrites the seed file to match. No-ops if the
    /// feature isn't configured (no path or no watched maps). Never throws — failures are logged and
    /// swallowed, since this is a best-effort side effect of a mutation that has already succeeded.
    /// </summary>
    ValueTask SyncWatchedMapsAsync(CancellationToken cancellationToken = default);
}
