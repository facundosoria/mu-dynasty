// <copyright file="AddPumpShotgunPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the project-specific pump shotgun and shell ammunition to an existing
/// Season 6 game configuration.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("08FBB0A7-4C66-43F8-A198-DA37DD0BFFBC")]
public class AddPumpShotgunPlugIn : UpdatePlugInBase
{
    private const string PlugInName = "Add Pump Shotgun";

    private const string PlugInDescription = "Adds the Pump Shotgun (4:25) and Shotgun Shells (4:26).";

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 07, 24, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        new Weapons(context, gameConfiguration).AddPumpShotgunItems();
        return default;
    }
}
