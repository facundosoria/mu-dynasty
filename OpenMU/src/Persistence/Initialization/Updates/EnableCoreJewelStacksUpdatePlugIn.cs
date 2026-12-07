// <copyright file="EnableCoreJewelStacksUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Enables natural stacks of up to 250 loose core jewels for Season 6.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("9bde0c58-72a3-45e1-9233-b72ce3b93cdd")]
public class EnableCoreJewelStacksUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The display name of the update.
    /// </summary>
    internal const string PlugInName = "Enable core jewel stacks";

    /// <summary>
    /// The display description of the update.
    /// </summary>
    internal const string PlugInDescription = "Allows loose Jewels of Bless, Soul, Life, and Chaos to stack up to 250.";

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
        foreach (var item in gameConfiguration.Items.Where(IsCoreJewel))
        {
            item.Durability = ItemConstants.CoreJewelStackCapacity;
        }

        return default;
    }

    private static bool IsCoreJewel(DataModel.Configuration.Items.ItemDefinition item)
    {
        var identifier = new ItemIdentifier(item.Number, item.Group);
        return identifier == ItemConstants.JewelOfBless
               || identifier == ItemConstants.JewelOfSoul
               || identifier == ItemConstants.JewelOfLife
               || identifier == ItemConstants.JewelOfChaos;
    }
}
