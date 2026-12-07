// <copyright file="RebalanceGrandMasterKitPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Re-cuts the wizard's kit and re-tunes it in seconds, as decided in
/// <c>docs/pve-balance/02-kits-por-clase.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// The class was the weakest in the game by a wide margin - about 57 percent below the median damage per use -
/// and its kit was upside down: Cometfall, which reaches three tiles and asks the wizard to stand next to the
/// monster, was among the ones which hit softest. It becomes Blast, the single target reference of the class at
/// 30 seconds, and it stops spilling onto the neighbours.
/// </para>
/// <para>
/// The three area skills each buy something different with the seconds they cost: Decay a tight radius at 45,
/// Ice Storm a wider one plus the ice element at 55, and Evil Spirit seven tiles of range at 60. Everything
/// else is second line at 60 seconds against a single target - still worth pressing for its element, its mana
/// or its reach, never the right answer against one monster.
/// </para>
/// <para>
/// Evil Spirit, Twister and Flame also lose the hit chance which decayed with the distance. Raised to the power
/// of the tiles between caster and target it left Flame dealing 61 damage at five tiles and Evil Spirit 257 at
/// seven: the skills with the longest reach in the class were the ones which could not be used at reach. What
/// the range costs is in the coefficients now, which is the one place the tuning lives.
/// </para>
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("7C3E5A19-46D2-4B87-9F10-2D64A8EC3B57")]
public class RebalanceGrandMasterKitPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Rebalance the Grand Master kit";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Re-cuts the wizard's kit: Blast becomes the single target skill and kills the reference monster in 30 seconds, Decay, Ice Storm and Evil Spirit are the three area skills at 45, 55 and 60, everything else is second line at 60, and Evil Spirit, Twister and Flame stop losing their hit chance with the distance.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override string DataInitializationKey => DataInitialization.Id;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 08, 27, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        this.RetypeBlastAsSingleTarget(gameConfiguration);
        this.RemoveDistanceFalloff(gameConfiguration);
        this.ApplyDamageCoefficients(context, gameConfiguration);
        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Makes Blast hit only the target the player picked, which leaves the class with exactly three skills that
    /// spread.
    /// </summary>
    /// <remarks>
    /// It keeps its animation and its falling comet - the client is told nothing about this - and the client
    /// already sends the key of the selected target with it, which is what <see cref="SkillType.AreaSkillExplicitTarget"/>
    /// needs. Contracted at 30 seconds against the 45, 55 and 60 of the area skills, leaving it spreading would
    /// have meant nobody ever presses one of those.
    /// </remarks>
    private void RetypeBlastAsSingleTarget(GameConfiguration gameConfiguration)
    {
        SkillNumber[] blast =
        [
            SkillNumber.Cometfall,
            SkillNumber.BlastStrengthener,
            SkillNumber.BlastStrengthenerDuelMaster,
        ];

        foreach (var number in blast)
        {
            if (gameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)number) is { } skill)
            {
                skill.SkillType = SkillType.AreaSkillExplicitTarget;
            }
        }
    }

    /// <summary>
    /// Stops Evil Spirit, Twister and Flame from losing their hit chance with every tile between the caster and
    /// the target.
    /// </summary>
    /// <remarks>
    /// The multiplier is raised to the power of the distance, so 0.7 at seven tiles left eight percent of a hit
    /// standing and Flame's 0.5 at five tiles left three. Skills whose only master versions have no settings of
    /// their own are left alone: with no <see cref="AreaSkillSettings"/> there is no decay to remove, and making
    /// one up here would be inventing data this update has no business inventing.
    /// </remarks>
    private void RemoveDistanceFalloff(GameConfiguration gameConfiguration)
    {
        SkillNumber[] withFalloff =
        [
            SkillNumber.EvilSpirit,
            SkillNumber.EvilSpiritStreng,
            SkillNumber.EvilSpiritStrengthenerDuelMaster,
            SkillNumber.Twister,
            SkillNumber.Flame,
            SkillNumber.FlameStrengthener,
            SkillNumber.FlameStrengthenerDuelMaster,
        ];

        foreach (var number in withFalloff)
        {
            if (gameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)number) is { AreaSkillSettings: { } settings })
            {
                settings.HitChancePerDistanceMultiplier = 1.0f;
            }
        }
    }

    /// <summary>
    /// Gives every attack skill of the class the damage coefficient which makes it take the seconds it owes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The coefficient replaces any final multiplier the skill had rather than being added next to it: the
    /// relationships are <see cref="AggregateType.AddRaw"/>, so two of them on the same attribute are summed and
    /// the tuning would be cancelled without anything failing.
    /// </para>
    /// <para>
    /// Unlike the other two classes this covers <b>every</b> attack skill the wizard has and not only the four
    /// which carry the kit. A skill left without a coefficient keeps <see cref="Stats.SkillMultiplier"/>, the
    /// constant 1 for this class - roughly eight times what the kit is tuned to - and would be the only skill
    /// anybody presses.
    /// </para>
    /// </remarks>
    private void ApplyDamageCoefficients(IContext context, GameConfiguration gameConfiguration)
    {
        var skillFinalMultiplier = Stats.SkillFinalMultiplier.GetPersistent(gameConfiguration);
        var skillMultiplier = Stats.SkillMultiplier.GetPersistent(gameConfiguration);

        foreach (var (number, coefficient) in SkillsInitializer.GrandMasterSkillCoefficients)
        {
            if (gameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)number) is not { } skill)
            {
                continue;
            }

            var existing = skill.AttributeRelationships
                .Where(r => r.TargetAttribute == skillFinalMultiplier)
                .ToList();
            foreach (var relationship in existing)
            {
                skill.AttributeRelationships.Remove(relationship);
            }

            skill.AttributeRelationships.Add(context.CreateNew<AttributeRelationship>(
                skillFinalMultiplier,
                coefficient,
                skillMultiplier,
                InputOperator.Multiply,
                default(AttributeDefinition?),
                AggregateType.AddRaw));
        }
    }
}
