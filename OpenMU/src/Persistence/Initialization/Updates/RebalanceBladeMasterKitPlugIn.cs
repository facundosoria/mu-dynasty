// <copyright file="RebalanceBladeMasterKitPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.CharacterClasses;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Re-cuts the knight's kit and re-tunes it in seconds, as decided in
/// <c>docs/pve-balance/02-kits-por-clase.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// The reference of this class is not a skill: it is the <b>combo</b>, which owes 30 seconds against the
/// reference monster with a full party's buffs up. Every skill of the kit is contracted slower than that, so
/// that comboing is the way the class fights and pressing one key is the fallback.
/// </para>
/// <para>
/// Twisting Slash becomes the one skill of the class which spreads, and it reaches five tiles instead of two -
/// which is what makes it, and the combo which ends in it, worth aiming at a group. Rageful Blow and Strike of
/// Destruction stop being area skills: both were faster per target than the skill which is supposed to own that
/// job, and Strike of Destruction reached further than it as well.
/// </para>
/// <para>
/// The last piece is the combo bonus itself. It is flat damage added after every multiplier, so no skill
/// coefficient touches it, and at its old value it was about a fifth of the reference monster's health in a
/// single hit.
/// </para>
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("2A9F4C61-5B08-4E72-9D3A-8C1467BE05F4")]
public class RebalanceBladeMasterKitPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Rebalance the Blade Master kit";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Re-cuts the knight's kit around its combo: the combo kills the reference monster in 30 seconds, Twisting Slash is the only area skill and its damage reaches five tiles, Rageful Blow and Strike of Destruction become single target, every skill is re-tuned to the seconds the balance plan asks for, and the combo bonus stops being a fifth of the monster's health in one hit.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override string DataInitializationKey => DataInitialization.Id;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 08, 21, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        this.RetypeSingleTargetSkills(gameConfiguration);
        this.WidenTwistingSlash(context, gameConfiguration);
        this.ApplyDamageCoefficients(context, gameConfiguration);
        this.RescaleComboBonus(gameConfiguration);
        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Makes Rageful Blow and Strike of Destruction hit only the target the player picked, which leaves
    /// Twisting Slash as the one area skill of the class.
    /// </summary>
    /// <remarks>
    /// Both keep their animation and their effect - the client is not told anything about this - and both stop
    /// spilling onto the neighbours. Rageful Blow is contracted at 35 seconds against Twisting Slash's 50, so
    /// leaving it spreading would have meant nobody ever presses the area skill; Strike of Destruction reaches
    /// five tiles, further than it, which would have been worse still.
    /// </remarks>
    private void RetypeSingleTargetSkills(GameConfiguration gameConfiguration)
    {
        SkillNumber[] singleTarget =
        [
            SkillNumber.RagefulBlow,
            SkillNumber.RagefulBlowStreng,
            SkillNumber.RagefulBlowMastery,
            SkillNumber.StrikeofDestruction,
            SkillNumber.StrikeofDestrStr,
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
    /// Gives Twisting Slash, and every master skill which replaces it, an effect range of five tiles.
    /// </summary>
    /// <remarks>
    /// Without an <see cref="AreaSkillSettings"/> the effect range falls back to the skill's range, which is
    /// two. The master versions need their own copy: a fresh database gets one because
    /// <c>AddMasterSkillDefinition</c> clones the settings of the skill it replaces, but a database which was
    /// initialized before this change has master skills with no settings at all - and mastering the skill would
    /// otherwise be the way to shrink it back to two tiles.
    /// </remarks>
    private void WidenTwistingSlash(IContext context, GameConfiguration gameConfiguration)
    {
        SkillNumber[] twisting =
        [
            SkillNumber.TwistingSlash,
            SkillNumber.TwistingSlashStreng,
            SkillNumber.TwistingSlashMastery,
            SkillNumber.TwistingSlashStrengthenerDuelMaster,
        ];

        foreach (var number in twisting)
        {
            if (gameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)number) is not { } skill)
            {
                continue;
            }

            if (skill.AreaSkillSettings is null)
            {
                var settings = context.CreateNew<AreaSkillSettings>();
                settings.MinimumNumberOfHitsPerTarget = 1;
                settings.MaximumNumberOfHitsPerTarget = 1;
                settings.HitChancePerDistanceMultiplier = 1.0f;
                settings.ProjectileCount = 1;
                skill.AreaSkillSettings = settings;
            }

            skill.AreaSkillSettings.EffectRange = SkillsInitializer.TwistingSlashEffectRange;
        }
    }

    /// <summary>
    /// Gives every skill of the kit the damage coefficient which makes it take the seconds it owes. The
    /// coefficient replaces any final multiplier the skill had, because the two would otherwise fight over the
    /// same attribute and be summed - which is exactly what would have happened to Falling Slash, whose old
    /// <c>Maximum</c> relationship against a multiplier of two would have cancelled the whole cut.
    /// </summary>
    private void ApplyDamageCoefficients(IContext context, GameConfiguration gameConfiguration)
    {
        var skillFinalMultiplier = Stats.SkillFinalMultiplier.GetPersistent(gameConfiguration);
        var skillMultiplier = Stats.SkillMultiplier.GetPersistent(gameConfiguration);

        foreach (var (number, coefficient) in SkillsInitializer.BladeMasterSkillCoefficients)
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
    /// Brings the combo bonus down to the share of each stat which makes a combo cycle take its 30 seconds.
    /// </summary>
    /// <remarks>
    /// The three relationships keep the same shape - strength, agility and energy at the same weight - so the
    /// combo goes on belonging to every build of the class and not to the one which happens to dump into the
    /// right stat.
    /// </remarks>
    private void RescaleComboBonus(GameConfiguration gameConfiguration)
    {
        var comboBonus = Stats.ComboBonus.GetPersistent(gameConfiguration);
        foreach (var characterClass in gameConfiguration.CharacterClasses)
        {
            foreach (var relationship in characterClass.AttributeCombinations.Where(r => r.TargetAttribute == comboBonus))
            {
                relationship.InputOperand = CharacterClassInitialization.DarkKnightComboBonusPerStat;
            }
        }
    }
}
