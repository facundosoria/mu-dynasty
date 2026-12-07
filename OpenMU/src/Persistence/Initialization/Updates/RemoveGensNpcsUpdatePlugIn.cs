// <copyright file="RemoveGensNpcsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Removes the two Gens faction NPC spawns (Gens Duprian in Lorencia, Gens Vanert in Noria) from
/// already-seeded databases. The Gens faction system is disabled for now.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("20effe16-7594-41f0-a9cd-935b33c83a6b")]
public class RemoveGensNpcsUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Remove Gens NPCs";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Removes the Gens Duprian (543, Lorencia) and Gens Vanert (544, Noria) NPC spawns, since the Gens faction system is disabled for now.";

    private const short DuprianNpcNumber = 543;
    private const short VanertNpcNumber = 544;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 07, 31, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        await RemoveGensSpawnAsync(context, gameConfiguration, Lorencia.Number, DuprianNpcNumber).ConfigureAwait(false);
        await RemoveGensSpawnAsync(context, gameConfiguration, Noria.Number, VanertNpcNumber).ConfigureAwait(false);
    }

    private static async ValueTask RemoveGensSpawnAsync(IContext context, GameConfiguration gameConfiguration, byte mapNumber, short npcNumber)
    {
        var map = gameConfiguration.Maps.FirstOrDefault(m => m.Number == mapNumber);
        var spawn = map?.MonsterSpawns.FirstOrDefault(s => s.MonsterDefinition?.Number == npcNumber);
        if (map is null || spawn is null)
        {
            return;
        }

        map.MonsterSpawns.Remove(spawn);
        await context.DeleteAsync(spawn).ConfigureAwait(false);
    }
}
