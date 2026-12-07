// <copyright file="FixPumpShotgunDefinitionPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Synchronizes the project-specific pump shotgun definition with the client
/// damage, requirements, drop, and ammunition rules.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("DDC67BFD-E3CC-468F-BEAC-6F251A2A93A8")]
public class FixPumpShotgunDefinitionPlugIn : UpdatePlugInBase
{
    private const string PlugInName = "Fix Pump Shotgun Definition";

    private const string PlugInDescription = "Synchronizes the Pump Shotgun (4:25) definition with the client.";

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 07, 26, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        new Weapons(context, gameConfiguration).AddPumpShotgunItems();
        return default;
    }
}
