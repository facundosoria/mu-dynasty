// <copyright file="FixTestGroundsServerAssignmentUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Assigns Test Grounds to existing server configurations after the initial map update.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("69af0e21-749f-4ea4-a5ae-8fc0ee2d59bf")]
public class FixTestGroundsServerAssignmentUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Assign Test Grounds to servers";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Ensures that existing game server configurations host the Test Grounds map.";

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 8, 12, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        await TestGroundsUpdateHelper.EnsureAppliedAsync(context, gameConfiguration).ConfigureAwait(false);
    }
}
