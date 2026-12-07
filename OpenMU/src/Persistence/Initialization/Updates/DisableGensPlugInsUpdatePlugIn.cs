// <copyright file="DisableGensPlugInsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Gens;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Deactivates the plug-ins of the gens system on already-seeded databases, because the game doesn't have gens.
/// So no map or warp requires a gens membership.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("6B1F4C2A-8D35-4E97-A0C6-5F2B9E7D1A48")]
public class DisableGensPlugInsUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Disable Gens";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Deactivates the plug-ins of the gens system, so that no map or warp requires a gens membership.";

    private static readonly Guid[] GensPlugInTypeIds =
    [
        typeof(GensFeaturePlugIn).GUID,
        typeof(GensBattleZonePlugIn).GUID,
        typeof(GensMembershipPlugIn).GUID,
        typeof(GensRankingPlugIn).GUID,
        typeof(GensRelationshipRulesPlugIn).GUID,
    ];

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        // A missing configuration is created as inactive on the server start, because the plug-ins are disabled by default.
        foreach (var plugInConfiguration in gameConfiguration.PlugInConfigurations.Where(c => GensPlugInTypeIds.Contains(c.TypeId)))
        {
            plugInConfiguration.IsActive = false;
        }

        return ValueTask.CompletedTask;
    }
}
