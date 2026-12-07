// <copyright file="FixPumpShotgunShellSlotPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Fixes the equipment slot type of project-specific shotgun shells in an
/// existing Season 6 game configuration.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("37735233-F2DD-45AA-8410-EBB061D46589")]
public class FixPumpShotgunShellSlotPlugIn : UpdatePlugInBase
{
    private const string PlugInName = "Fix Pump Shotgun Shell Slot";

    private const string PlugInDescription = "Assigns Shotgun Shells (4:26) to the canonical bolt ammunition slot.";

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 07, 25, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        new Weapons(context, gameConfiguration).AddPumpShotgunItems();
        return default;
    }
}
