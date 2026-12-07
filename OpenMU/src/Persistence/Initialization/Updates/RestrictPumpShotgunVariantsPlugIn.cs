// <copyright file="RestrictPumpShotgunVariantsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Removes unsupported excellent and ancient variants from the project-specific
/// pump-shotgun definition.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("040D3193-E21C-45D7-9D05-65BB68F42EE8")]
public class RestrictPumpShotgunVariantsPlugIn : UpdatePlugInBase
{
    private const string PlugInName = "Restrict Pump Shotgun Variants";

    private const string PlugInDescription = "Prevents excellent and ancient Pump Shotgun (4:25) variants which exceed the client's 16-bit damage range.";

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
