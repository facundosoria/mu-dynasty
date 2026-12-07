// <copyright file="AddIcarusCondraSpotUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the Condra hunting spot in Icarus around Eskoria's current location.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("3cbe1269-c00a-4bb4-bf74-1e2973e2d2be")]
public class AddIcarusCondraSpotUpdatePlugIn : UpdatePlugInBase
{
    private const short CondraNumber = 575;
    private const short IcarusSpotSpawnNumber = 200;
    private const byte SpotX1 = 13;
    private const byte SpotX2 = 33;
    private const byte SpotY1 = 16;
    private const byte SpotY2 = 36;
    private const short SpotQuantity = 20;

    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Add Icarus Condra spot";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Adds a large automatic Condra spawn area in Icarus around coordinates 23,26.";

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 08, 03, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var icarus = gameConfiguration.Maps.FirstOrDefault(map => map.Number == Icarus.Number);
        var condra = gameConfiguration.Monsters.FirstOrDefault(monster => monster.Number == CondraNumber);
        if (icarus is null || condra is null)
        {
            return default;
        }

        var spawn = icarus.MonsterSpawns.FirstOrDefault(area => area.MonsterDefinition?.Number == CondraNumber
            && area.X1 == SpotX1
            && area.X2 == SpotX2
            && area.Y1 == SpotY1
            && area.Y2 == SpotY2);
        if (spawn is null)
        {
            spawn = context.CreateNew<MonsterSpawnArea>();
            icarus.MonsterSpawns.Add(spawn);
            spawn.SetGuid(Icarus.Number, IcarusSpotSpawnNumber);
            spawn.GameMap = icarus;
        }

        spawn.MonsterDefinition = condra;
        spawn.Quantity = SpotQuantity;
        spawn.SpawnTrigger = SpawnTrigger.Automatic;
        spawn.Direction = Direction.Undefined;
        spawn.X1 = SpotX1;
        spawn.X2 = SpotX2;
        spawn.Y1 = SpotY1;
        spawn.Y2 = SpotY2;

        return default;
    }
}
