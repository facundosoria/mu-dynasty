// <copyright file="AddBladeRhythmUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Attributes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Gives the magic gladiator a party buff, Blade Rhythm.
/// </summary>
/// <remarks>
/// Every other class brings something to a party: the dark knight swell life, the elf greater damage and
/// greater defense, the dark lord increase critical damage, the rage fighter its three. The magic gladiator
/// brought nothing, so a party had no reason to want one beyond its own damage.
/// <para>
/// Blade Rhythm speeds the whole party up by a percentage - attack speed and magic speed alike, so it is
/// worth the same to an archer elf and to a wizard. Both its strength and its duration scale with the sum of
/// the caster's four stats with equal weight, which is the rule the balance plan sets for buffs: the best
/// buffer must not be the build which cannot fight.
/// </para>
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("3C7D0B85-6E19-4A2F-8B41-D5E0A9C63F72")]
public class AddBladeRhythmUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Add Blade Rhythm";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Adds Blade Rhythm, the party buff of the magic gladiator: it raises the attack and magic speed of the whole party by up to 30 percent for up to a minute, scaled by the caster's stats. It is learned from the new Orb of Blade Rhythm.";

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
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.MagicEffects.Any(m => m.Number == (short)MagicEffectNumber.BladeRhythm))
        {
            return ValueTask.CompletedTask;
        }

        this.AddAttackSpeedIncreaseAttribute(context, gameConfiguration);

        new BladeRhythmEffectInitializer(context, gameConfiguration).Initialize();

        var skillsInitializer = new SkillsInitializer(context, gameConfiguration);
        skillsInitializer.AddBladeRhythmSkill();

        var skill = gameConfiguration.Skills.First(s => s.Number == (short)SkillNumber.BladeRhythm);
        skill.MagicEffectDef = gameConfiguration.MagicEffects.First(m => m.Number == (short)MagicEffectNumber.BladeRhythm);

        new Orbs(context, gameConfiguration).AddBladeRhythmOrb();

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Creates the multiplicative attack speed attribute and wires it into every character class. A fresh
    /// initialization gets it from <see cref="CharacterClasses.CharacterClassInitialization"/>; an existing
    /// database has to be given it here, base value included - without the base value of 1 the multiplier
    /// would zero out the attack speed of every character in the game.
    /// </summary>
    private void AddAttackSpeedIncreaseAttribute(IContext context, GameConfiguration gameConfiguration)
    {
        var attackSpeedIncrease = gameConfiguration.Attributes.FirstOrDefault(a => a.Id == Stats.AttackSpeedIncrease.Id);
        if (attackSpeedIncrease is null)
        {
            attackSpeedIncrease = context.CreateNew<AttributeDefinition>(Stats.AttackSpeedIncrease.Id, Stats.AttackSpeedIncrease.Designation, Stats.AttackSpeedIncrease.Description);
            gameConfiguration.Attributes.Add(attackSpeedIncrease);
        }

        var attackSpeed = Stats.AttackSpeed.GetPersistent(gameConfiguration);
        var magicSpeed = Stats.MagicSpeed.GetPersistent(gameConfiguration);

        foreach (var characterClass in gameConfiguration.CharacterClasses)
        {
            if (characterClass.AttributeCombinations.Any(c => c.InputAttribute == attackSpeedIncrease))
            {
                continue;
            }

            characterClass.AttributeCombinations.Add(context.CreateNew<AttributeRelationship>(
                attackSpeed,
                1,
                attackSpeedIncrease,
                InputOperator.Multiply,
                default(AttributeDefinition?),
                AggregateType.Multiplicate));

            characterClass.AttributeCombinations.Add(context.CreateNew<AttributeRelationship>(
                magicSpeed,
                1,
                attackSpeedIncrease,
                InputOperator.Multiply,
                default(AttributeDefinition?),
                AggregateType.Multiplicate));

            characterClass.BaseAttributeValues.Add(context.CreateNew<ConstValueAttribute>(1f, attackSpeedIncrease, AggregateType.AddRaw));
        }
    }
}
