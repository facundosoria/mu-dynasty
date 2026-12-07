// <copyright file="RequireWeaponForTwistingSlashUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Base update which makes Twisting Slash require an equipped weapon.
/// </summary>
public abstract class RequireWeaponForTwistingSlashUpdatePlugInBase : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Require Weapon for Twisting Slash";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Makes Twisting Slash require at least one equipped weapon.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 08, 03, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Skills.FirstOrDefault(skill => skill.Number == (short)SkillNumber.TwistingSlash) is { } twistingSlash)
        {
            twistingSlash.MovesToTarget = true;
        }

        await Task.CompletedTask.ConfigureAwait(false);
    }
}

/// <summary>
/// Applies the Twisting Slash weapon requirement to version 0.95d game configurations.
/// </summary>
[PlugIn]
[Display(Name = RequireWeaponForTwistingSlashUpdatePlugInBase.PlugInName, Description = RequireWeaponForTwistingSlashUpdatePlugInBase.PlugInDescription)]
[Guid("E7B91B91-A2AF-4AC5-9912-235371425036")]
public class RequireWeaponForTwistingSlashUpdatePlugIn095d : RequireWeaponForTwistingSlashUpdatePlugInBase
{
    /// <inheritdoc />
    public override string DataInitializationKey => Version095d.DataInitialization.Id;
}

/// <summary>
/// Applies the Twisting Slash weapon requirement to Season 6 game configurations.
/// </summary>
[PlugIn]
[Display(Name = RequireWeaponForTwistingSlashUpdatePlugInBase.PlugInName, Description = RequireWeaponForTwistingSlashUpdatePlugInBase.PlugInDescription)]
[Guid("B1FCD308-9229-4D20-9E6C-E5D6A0F8F66A")]
public class RequireWeaponForTwistingSlashUpdatePlugInSeason6 : RequireWeaponForTwistingSlashUpdatePlugInBase
{
    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;
}
