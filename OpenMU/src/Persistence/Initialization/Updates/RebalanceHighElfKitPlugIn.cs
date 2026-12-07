// <copyright file="RebalanceHighElfKitPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Attributes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Re-cuts the elf's kit and re-tunes it in seconds, as decided in <c>docs/pve-balance/02-kits-por-clase.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Four skills with four jobs, each of them owing a number of seconds against the reference monster with the
/// buffs of a full party up: Triple Shot 30 seconds point blank, Ice Arrow 40 with its freeze and Penetration 40
/// at range, all three on a single target, and Multi-Shot 50 as the one and only area skill. Starfall leaves the
/// class - it hit hardest from the longest range and there was no reason to press anything else.
/// </para>
/// <para>
/// The support skills change with them: Heal, Greater Defense and Greater Damage stop scaling with energy alone
/// and start scaling with the four stats at the same weight, so that the elf who buffs best is no longer the one
/// who cannot fight.
/// </para>
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("6E4C1F27-9A83-4D5B-8C10-27D9B4F0A6E3")]
public class RebalanceHighElfKitPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Rebalance the High Elf kit";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Re-cuts the elf's kit: Triple Shot and Penetration become single target skills, Multi-Shot is the only area one and reaches three tiles, Ice Arrow keeps its freeze at six tiles, Starfall leaves the class, and every one of them is re-tuned so it takes the seconds the balance plan asks for. Her support skills scale with all four stats instead of energy alone.";

    /// <summary>
    /// The frustum distance of Multi-Shot's cone: one tile past its range, like the range itself a third of
    /// what it was.
    /// </summary>
    private const float MultiShotFrustumDistance = 4f;

    /// <summary>
    /// How long Ice Arrow freezes its target, in seconds.
    /// </summary>
    private const int IceArrowFreezeSeconds = 3;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override string DataInitializationKey => DataInitialization.Id;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 08, 20, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        this.RetypeSingleTargetSkills(gameConfiguration);
        this.ShortenRanges(gameConfiguration);
        this.ShortenIceArrowFreeze(gameConfiguration);
        this.ApplyDamageCoefficients(context, gameConfiguration);
        this.ScaleElfBuffsWithAllStats(context, gameConfiguration);
        await this.RemoveStarfallAsync(context, gameConfiguration).ConfigureAwait(false);
    }

    /// <summary>
    /// Makes Triple Shot and Penetration hit only the target the player picked, which leaves Multi-Shot as the
    /// one area skill of the class.
    /// </summary>
    /// <remarks>
    /// Triple Shot keeps its three arrows, its cone and its deferred hits - the pattern which rewards shooting
    /// from up close - and only stops spilling onto the neighbours. Penetration's line was wide enough to cover
    /// a whole clump of monsters, which made it a second spot skill, and a faster one than the skill which owns
    /// that job.
    /// </remarks>
    private void RetypeSingleTargetSkills(GameConfiguration gameConfiguration)
    {
        SkillNumber[] singleTarget =
        [
            SkillNumber.TripleShot,
            SkillNumber.TripleShotStrengthener,
            SkillNumber.TripleShotMastery,
            SkillNumber.Penetration,
            SkillNumber.PenetrationStrengthener,
        ];

        foreach (var number in singleTarget)
        {
            if (gameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)number) is { } skill)
            {
                skill.SkillType = SkillType.AreaSkillExplicitTarget;
            }
        }
    }

    /// <summary>
    /// Multi-Shot pays for its wide cone with range, and Ice Arrow stops out-ranging the rest of the kit.
    /// </summary>
    private void ShortenRanges(GameConfiguration gameConfiguration)
    {
        foreach (var number in new[] { SkillNumber.MultiShot, SkillNumber.MultiShotStreng, SkillNumber.MultiShotMastery })
        {
            if (gameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)number) is { } skill)
            {
                skill.Range = 3;
                if (skill.AreaSkillSettings is { } settings)
                {
                    settings.FrustumDistance = MultiShotFrustumDistance;
                }
            }
        }

        foreach (var number in new[] { SkillNumber.IceArrow, SkillNumber.IceArrowStrengthener })
        {
            if (gameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)number) is { } skill)
            {
                skill.Range = 6;
            }
        }
    }

    /// <summary>
    /// Cuts the freeze of Ice Arrow from five seconds to three, which is the control the kit pays damage for.
    /// </summary>
    private void ShortenIceArrowFreeze(GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.MagicEffects.FirstOrDefault(m => m.Number == (short)MagicEffectNumber.Freeze) is { Duration: { } duration })
        {
            duration.ConstantValue.Value = IceArrowFreezeSeconds;
        }
    }

    /// <summary>
    /// Gives every skill of the kit the damage coefficient which makes it take the seconds it owes. The
    /// coefficient replaces any final multiplier the skill had, because the two would otherwise fight over the
    /// same attribute and the last one added would win by accident.
    /// </summary>
    private void ApplyDamageCoefficients(IContext context, GameConfiguration gameConfiguration)
    {
        var skillFinalMultiplier = Stats.SkillFinalMultiplier.GetPersistent(gameConfiguration);
        var skillMultiplier = Stats.SkillMultiplier.GetPersistent(gameConfiguration);

        foreach (var (number, coefficient) in SkillsInitializer.ElfSkillCoefficients)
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

    /// <summary>
    /// Rewrites the three support effects of the elf so that they read the sum of strength, agility, vitality
    /// and energy instead of energy alone, each stat with the same weight and the same divisor the skill used
    /// for energy.
    /// </summary>
    private void ScaleElfBuffsWithAllStats(IContext context, GameConfiguration gameConfiguration)
    {
        (MagicEffectNumber Effect, AttributeDefinition Target, float StatsPerUnit)[] buffs =
        [
            (MagicEffectNumber.GreaterDamage, Stats.GreaterDamageBonus, 7f),
            (MagicEffectNumber.GreaterDefense, Stats.GreaterDefenseBonus, 8f),
            (MagicEffectNumber.Heal, Stats.CurrentHealth, 5f),
        ];

        var totalEnergy = Stats.TotalEnergy.GetPersistent(gameConfiguration);
        foreach (var (effectNumber, targetAttribute, statsPerUnit) in buffs)
        {
            if (gameConfiguration.MagicEffects.FirstOrDefault(m => m.Number == (short)effectNumber) is not { } effect)
            {
                continue;
            }

            var target = targetAttribute.GetPersistent(gameConfiguration);

            // The master skill placeholder shares the target, so the power-up is the one which still scales
            // with energy alone - none once the update has run.
            var boost = effect.PowerUpDefinitions
                .Where(p => p.TargetAttribute == target)
                .Select(p => p.Boost)
                .FirstOrDefault(b => b is { RelatedValues.Count: 1 } && b.RelatedValues.First().InputAttribute == totalEnergy);
            if (boost is null)
            {
                continue;
            }

            var energyRelationship = boost.RelatedValues.First();
            boost.RelatedValues.Remove(energyRelationship);
            boost.AddFourStatScaling(context, gameConfiguration, statsPerUnit);
        }
    }

    /// <summary>
    /// Takes Starfall out of the elf's kit: no class qualifies for it any more, and the elves who had learned
    /// it lose it, because a skill nobody qualifies for would otherwise sit in their list forever.
    /// </summary>
    private async ValueTask RemoveStarfallAsync(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)SkillNumber.Starfall) is not { } starfall)
        {
            return;
        }

        starfall.QualifiedCharacters.Clear();

        var characters = await context.GetAsync<Character>().ConfigureAwait(false);
        foreach (var character in characters)
        {
            var learned = character.LearnedSkills.FirstOrDefault(l => l.Skill?.Number == starfall.Number);
            if (learned is not null)
            {
                character.LearnedSkills.Remove(learned);
            }
        }
    }
}
