// <copyright file="RebalanceHighElfKitUpdateTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Attributes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.CharacterClasses;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the update which re-cuts and re-tunes the elf's kit on a database which already exists.
/// </summary>
[TestFixture]
internal class RebalanceHighElfKitUpdateTests
{
    /// <summary>
    /// Verifies the update is registered under its own key and against the Season 6 data.
    /// </summary>
    [Test]
    public void UpdateIsRegisteredUnderItsOwnKey()
    {
        var update = new RebalanceHighElfKitPlugIn();

        Assert.Multiple(() =>
        {
            Assert.That(update.Key, Is.EqualTo(new Guid("6E4C1F27-9A83-4D5B-8C10-27D9B4F0A6E3")));
            Assert.That(update.DataInitializationKey, Is.EqualTo(DataInitialization.Id));
        });
    }

    /// <summary>
    /// Verifies the shape of the kit: which skill hits what, how far each of them reaches, and how long the
    /// freeze lasts.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateRecutsTheKitAsync()
    {
        using var context = new InMemoryPersistenceContextProvider().CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new RebalanceHighElfKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var tripleShot = Skill(configuration, SkillNumber.TripleShot);
        var penetration = Skill(configuration, SkillNumber.Penetration);
        var multiShot = Skill(configuration, SkillNumber.MultiShot);
        var iceArrow = Skill(configuration, SkillNumber.IceArrow);
        var freeze = configuration.MagicEffects.First(m => m.Number == (short)MagicEffectNumber.Freeze);

        Assert.Multiple(() =>
        {
            Assert.That(tripleShot.SkillType, Is.EqualTo(SkillType.AreaSkillExplicitTarget), "It is her single target skill now, but it keeps its three arrows.");
            Assert.That(penetration.SkillType, Is.EqualTo(SkillType.AreaSkillExplicitTarget), "Single target as well: Multi-Shot is the only area skill left.");
            Assert.That(multiShot.SkillType, Is.EqualTo(SkillType.AreaSkillAutomaticHits), "The one skill of the kit which is still an area skill.");
            Assert.That(multiShot.Range, Is.EqualTo(3), "The spot skill pays for its cone with range.");
            Assert.That(multiShot.AreaSkillSettings!.FrustumDistance, Is.EqualTo(4f), "The cone has to shrink with the range, or it reaches past it.");
            Assert.That(iceArrow.Range, Is.EqualTo(6), "Nothing in the kit reaches further than six.");
            Assert.That(freeze.Duration!.ConstantValue.Value, Is.EqualTo(3f), "Three seconds of freeze is what the damage pays for.");
        });
    }

    /// <summary>
    /// Verifies every skill of the kit ends up with exactly one damage coefficient, and with the value the
    /// measurement settled on. Two of them would fight over the same attribute.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateGivesEachSkillItsCoefficientOnceAsync()
    {
        using var context = new InMemoryPersistenceContextProvider().CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new RebalanceHighElfKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            foreach (var (number, coefficient) in SkillsInitializer.ElfSkillCoefficients)
            {
                var multipliers = Skill(configuration, number).AttributeRelationships
                    .Where(r => r.TargetAttribute?.Id == Stats.SkillFinalMultiplier.Id)
                    .ToList();

                Assert.That(multipliers, Has.Count.EqualTo(1), $"{number} must carry one coefficient and no leftovers.");
                Assert.That(multipliers[0].InputOperand, Is.EqualTo(coefficient).Within(0.0001f));
                Assert.That(multipliers[0].InputAttribute?.Id, Is.EqualTo(Stats.SkillMultiplier.Id));
            }
        });
    }

    /// <summary>
    /// Verifies the three support skills read the four stats with the same weight, which is the whole point of
    /// the change: the elf who buffs best must not be the one who cannot fight.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateScalesTheSupportSkillsWithAllFourStatsAsync()
    {
        using var context = new InMemoryPersistenceContextProvider().CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new RebalanceHighElfKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        (MagicEffectNumber Effect, float StatsPerUnit)[] expectations =
        [
            (MagicEffectNumber.GreaterDamage, 7f),
            (MagicEffectNumber.GreaterDefense, 8f),
            (MagicEffectNumber.Heal, 5f),
        ];

        Assert.Multiple(() =>
        {
            foreach (var (effectNumber, statsPerUnit) in expectations)
            {
                var boost = ScaledBoost(configuration, effectNumber);
                var inputs = boost.RelatedValues.Select(r => r.InputAttribute?.Id).ToList();

                Assert.That(inputs, Has.Count.EqualTo(4), $"{effectNumber} has to read all four stats.");
                Assert.That(inputs, Does.Contain(Stats.TotalStrength.Id).And.Contain(Stats.TotalAgility.Id).And.Contain(Stats.TotalVitality.Id).And.Contain(Stats.TotalEnergy.Id));
                Assert.That(
                    boost.RelatedValues.Select(r => r.InputOperand).Distinct().Single(),
                    Is.EqualTo(1f / statsPerUnit).Within(0.0001f),
                    $"{effectNumber} has to keep its divisor and give every stat the same weight.");
            }
        });
    }

    /// <summary>
    /// Verifies Starfall leaves the class and the elves who had it lose it - a skill nobody qualifies for would
    /// otherwise sit in their list for good.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateTakesStarfallAwayAsync()
    {
        using var context = new InMemoryPersistenceContextProvider().CreateNewContext();
        var configuration = CreateConfiguration(context);
        var character = CreateElfWithStarfall(context, configuration);

        await new RebalanceHighElfKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(Skill(configuration, SkillNumber.Starfall).QualifiedCharacters, Is.Empty);
            Assert.That(character.LearnedSkills.Any(s => s.Skill?.Number == (short)SkillNumber.Starfall), Is.False);
            Assert.That(character.LearnedSkills.Any(s => s.Skill?.Number == (short)SkillNumber.TripleShot), Is.True, "Only Starfall goes away.");
        });
    }

    /// <summary>
    /// A database which already ran the update must not get a second copy of anything, because re-running an
    /// update is what happens whenever a version number has to move.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateIsIdempotentAsync()
    {
        using var context = new InMemoryPersistenceContextProvider().CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new RebalanceHighElfKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await new RebalanceHighElfKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var greaterDamage = ScaledBoost(configuration, MagicEffectNumber.GreaterDamage);

        Assert.Multiple(() =>
        {
            Assert.That(
                Skill(configuration, SkillNumber.TripleShot).AttributeRelationships.Count(r => r.TargetAttribute?.Id == Stats.SkillFinalMultiplier.Id),
                Is.EqualTo(1),
                "A second coefficient would double the damage of the skill.");
            Assert.That(
                greaterDamage.RelatedValues,
                Has.Count.EqualTo(4),
                "A second pass must not add the four stats again.");
        });
    }

    private static Skill Skill(GameConfiguration configuration, SkillNumber number)
    {
        return configuration.Skills.First(s => s.Number == (short)number);
    }

    /// <summary>
    /// The boost which reads the stats. The master skill placeholder next to it reads none and must stay so.
    /// </summary>
    private static PowerUpDefinitionValue ScaledBoost(GameConfiguration configuration, MagicEffectNumber number)
    {
        var effect = configuration.MagicEffects.First(m => m.Number == (short)number);
        return effect.PowerUpDefinitions.Select(p => p.Boost!).Single(b => b.RelatedValues.Count > 0);
    }

    private static Character CreateElfWithStarfall(IContext context, GameConfiguration configuration)
    {
        var character = context.CreateNew<Character>();
        character.Name = "TestElf";
        character.CharacterClass = configuration.CharacterClasses.First();
        foreach (var number in new[] { SkillNumber.Starfall, SkillNumber.TripleShot })
        {
            var entry = context.CreateNew<SkillEntry>();
            entry.Skill = Skill(configuration, number);
            character.LearnedSkills.Add(entry);
        }

        return character;
    }

    private static GameConfiguration CreateConfiguration(IContext context)
    {
        var configuration = context.CreateNew<GameConfiguration>();

        AttributeDefinition[] stats =
        [
            Stats.SkillMultiplier,
            Stats.SkillFinalMultiplier,
            Stats.TotalStrength,
            Stats.TotalAgility,
            Stats.TotalVitality,
            Stats.TotalEnergy,
            Stats.GreaterDamageBonus,
            Stats.GreaterDefenseBonus,
            Stats.CurrentHealth,
        ];

        foreach (var stat in stats)
        {
            configuration.Attributes.Add(context.CreateNew<AttributeDefinition>(stat.Id, stat.Designation, stat.Description));
        }

        var elfClass = context.CreateNew<CharacterClass>();
        elfClass.Number = (byte)CharacterClassNumber.HighElf;
        configuration.CharacterClasses.Add(elfClass);

        AddSkill(SkillNumber.TripleShot, 6, SkillType.AreaSkillAutomaticHits);

        // The master versions of the kit, which inherit the behaviour of the skill they replace and therefore
        // have to inherit its coefficient too.
        AddSkill(SkillNumber.TripleShotStrengthener, 6, SkillType.AreaSkillAutomaticHits);
        AddSkill(SkillNumber.TripleShotMastery, 6, SkillType.AreaSkillAutomaticHits);
        AddSkill(SkillNumber.IceArrowStrengthener, 8, SkillType.DirectHit);
        AddSkill(SkillNumber.PenetrationStrengthener, 6, SkillType.AreaSkillAutomaticHits);
        var multiShot = AddSkill(SkillNumber.MultiShot, 6, SkillType.AreaSkillAutomaticHits);
        multiShot.AreaSkillSettings = context.CreateNew<AreaSkillSettings>();
        multiShot.AreaSkillSettings.FrustumDistance = 7f;

        // The two which already carried a final multiplier of 2: the update has to replace it, not stack on it.
        AddSkill(SkillNumber.IceArrow, 8, SkillType.DirectHit, 2f);
        AddSkill(SkillNumber.Penetration, 6, SkillType.AreaSkillAutomaticHits, 2f);

        var starfall = AddSkill(SkillNumber.Starfall, 8, SkillType.DirectHit, 2f);
        starfall.QualifiedCharacters.Add(elfClass);

        AddEnergyScaledEffect(MagicEffectNumber.GreaterDamage, Stats.GreaterDamageBonus, 1f / 7f);
        AddEnergyScaledEffect(MagicEffectNumber.GreaterDefense, Stats.GreaterDefenseBonus, 1f / 8f);
        AddEnergyScaledEffect(MagicEffectNumber.Heal, Stats.CurrentHealth, 1f / 5f);

        var freeze = context.CreateNew<MagicEffectDefinition>();
        freeze.Number = (short)MagicEffectNumber.Freeze;
        freeze.Duration = context.CreateNew<PowerUpDefinitionValue>();
        freeze.Duration.ConstantValue.Value = 5f;
        configuration.MagicEffects.Add(freeze);

        return configuration;

        Skill AddSkill(SkillNumber number, short range, SkillType skillType, float? finalMultiplier = null)
        {
            var skill = context.CreateNew<Skill>();
            skill.Number = (short)number;
            skill.Name = number.ToString();
            skill.Range = range;
            skill.SkillType = skillType;
            skill.QualifiedCharacters.Add(elfClass);
            if (finalMultiplier is { } multiplier)
            {
                skill.AttributeRelationships.Add(context.CreateNew<AttributeRelationship>(
                    Stats.SkillFinalMultiplier.GetPersistent(configuration),
                    multiplier,
                    Stats.SkillMultiplier.GetPersistent(configuration),
                    InputOperator.Multiply,
                    default(AttributeDefinition?),
                    AggregateType.AddRaw));
            }

            configuration.Skills.Add(skill);
            return skill;
        }

        void AddEnergyScaledEffect(MagicEffectNumber number, AttributeDefinition target, float operand)
        {
            var effect = context.CreateNew<MagicEffectDefinition>();
            effect.Number = (short)number;
            configuration.MagicEffects.Add(effect);

            if (number != MagicEffectNumber.Heal)
            {
                var placeholder = context.CreateNew<PowerUpDefinition>();
                placeholder.TargetAttribute = target.GetPersistent(configuration);
                placeholder.Boost = context.CreateNew<PowerUpDefinitionValue>();
                effect.PowerUpDefinitions.Add(placeholder);
            }

            var powerUp = context.CreateNew<PowerUpDefinition>();
            powerUp.TargetAttribute = target.GetPersistent(configuration);
            powerUp.Boost = context.CreateNew<PowerUpDefinitionValue>();

            var perEnergy = context.CreateNew<AttributeRelationship>();
            perEnergy.InputAttribute = Stats.TotalEnergy.GetPersistent(configuration);
            perEnergy.InputOperator = InputOperator.Multiply;
            perEnergy.InputOperand = operand;
            powerUp.Boost.RelatedValues.Add(perEnergy);

            effect.PowerUpDefinitions.Add(powerUp);
        }
    }
}
