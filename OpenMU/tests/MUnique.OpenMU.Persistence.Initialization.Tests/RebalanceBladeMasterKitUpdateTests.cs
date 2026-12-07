// <copyright file="RebalanceBladeMasterKitUpdateTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.CharacterClasses;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the update which re-cuts and re-tunes the knight's kit on a database which already exists.
/// </summary>
[TestFixture]
internal class RebalanceBladeMasterKitUpdateTests
{
    /// <summary>
    /// Verifies the update is registered under its own key and against the Season 6 data.
    /// </summary>
    [Test]
    public void UpdateIsRegisteredUnderItsOwnKey()
    {
        var update = new RebalanceBladeMasterKitPlugIn();

        Assert.Multiple(() =>
        {
            Assert.That(update.Key, Is.EqualTo(new Guid("2A9F4C61-5B08-4E72-9D3A-8C1467BE05F4")));
            Assert.That(update.DataInitializationKey, Is.EqualTo(DataInitialization.Id));
        });
    }

    /// <summary>
    /// Verifies the shape of the kit: which skill spreads, and how far the one which does reaches.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateLeavesTwistingSlashAsTheOnlyAreaSkillAsync()
    {
        using var context = new InMemoryPersistenceContextProvider().CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new RebalanceBladeMasterKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var twisting = Skill(configuration, SkillNumber.TwistingSlash);
        var rageful = Skill(configuration, SkillNumber.RagefulBlow);
        var destruction = Skill(configuration, SkillNumber.StrikeofDestruction);

        Assert.Multiple(() =>
        {
            Assert.That(twisting.SkillType, Is.EqualTo(SkillType.AreaSkillAutomaticHits), "The one skill of the kit which still spreads.");
            Assert.That(twisting.AreaSkillSettings!.EffectRange, Is.EqualTo(5), "Its damage has to reach five tiles, not the two of its range.");
            Assert.That(twisting.Range, Is.EqualTo(2), "The range is how close the target has to be to start the spin, and it does not move.");
            Assert.That(rageful.SkillType, Is.EqualTo(SkillType.AreaSkillExplicitTarget), "Contracted at 35 seconds, so it cannot also spread.");
            Assert.That(destruction.SkillType, Is.EqualTo(SkillType.AreaSkillExplicitTarget), "Five tiles of range plus an area would out-spot the spot skill.");
        });
    }

    /// <summary>
    /// Verifies the master versions of Twisting Slash reach as far as the skill they replace. A database which
    /// was initialized before this change has master skills with no area settings at all, so mastering the
    /// skill would otherwise be the way to shrink it back to two tiles.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateWidensTheMasterVersionsOfTwistingSlashAsync()
    {
        using var context = new InMemoryPersistenceContextProvider().CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new RebalanceBladeMasterKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        SkillNumber[] masters =
        [
            SkillNumber.TwistingSlashStreng,
            SkillNumber.TwistingSlashMastery,
            SkillNumber.TwistingSlashStrengthenerDuelMaster,
        ];

        Assert.Multiple(() =>
        {
            foreach (var number in masters)
            {
                Assert.That(Skill(configuration, number).AreaSkillSettings?.EffectRange, Is.EqualTo(5), $"{number} has to reach as far as the skill it replaces.");
            }
        });
    }

    /// <summary>
    /// Verifies every skill of the kit ends up with exactly one damage coefficient, and with the value the
    /// measurement settled on. Two of them would be summed over the same attribute - which is what would have
    /// happened to Falling Slash, whose old <c>Maximum</c> relationship would have cancelled the whole cut.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateGivesEachSkillItsCoefficientOnceAsync()
    {
        using var context = new InMemoryPersistenceContextProvider().CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new RebalanceBladeMasterKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            foreach (var (number, coefficient) in SkillsInitializer.BladeMasterSkillCoefficients)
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
    /// Verifies the combo bonus comes down, and that the three stats keep the same weight - the rule which
    /// stops the combo from belonging to one build of the class.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateRescalesTheComboBonusAsync()
    {
        using var context = new InMemoryPersistenceContextProvider().CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new RebalanceBladeMasterKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var comboBonus = configuration.CharacterClasses
            .SelectMany(c => c.AttributeCombinations)
            .Where(r => r.TargetAttribute?.Id == Stats.ComboBonus.Id)
            .ToList();

        Assert.Multiple(() =>
        {
            Assert.That(comboBonus, Has.Count.EqualTo(3), "Strength, agility and energy, one relationship each.");
            Assert.That(
                comboBonus.Select(r => r.InputOperand).Distinct().Single(),
                Is.EqualTo(CharacterClassInitialization.DarkKnightComboBonusPerStat).Within(0.0001f));
            Assert.That(
                comboBonus.Select(r => r.InputAttribute?.Id),
                Does.Contain(Stats.TotalStrength.Id).And.Contain(Stats.TotalAgility.Id).And.Contain(Stats.TotalEnergy.Id));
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

        await new RebalanceBladeMasterKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await new RebalanceBladeMasterKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var twisting = Skill(configuration, SkillNumber.TwistingSlash);

        Assert.Multiple(() =>
        {
            Assert.That(
                twisting.AttributeRelationships.Count(r => r.TargetAttribute?.Id == Stats.SkillFinalMultiplier.Id),
                Is.EqualTo(1),
                "A second coefficient would double the damage of the skill.");
            Assert.That(twisting.AreaSkillSettings!.EffectRange, Is.EqualTo(5));
            Assert.That(
                configuration.CharacterClasses.SelectMany(c => c.AttributeCombinations).Count(r => r.TargetAttribute?.Id == Stats.ComboBonus.Id),
                Is.EqualTo(3));
        });
    }

    private static Skill Skill(GameConfiguration configuration, SkillNumber number)
    {
        return configuration.Skills.First(s => s.Number == (short)number);
    }

    private static GameConfiguration CreateConfiguration(IContext context)
    {
        var configuration = context.CreateNew<GameConfiguration>();

        AttributeDefinition[] stats =
        [
            Stats.SkillMultiplier,
            Stats.SkillFinalMultiplier,
            Stats.ComboBonus,
            Stats.TotalStrength,
            Stats.TotalAgility,
            Stats.TotalEnergy,
        ];

        foreach (var stat in stats)
        {
            configuration.Attributes.Add(context.CreateNew<AttributeDefinition>(stat.Id, stat.Designation, stat.Description));
        }

        var knightClass = context.CreateNew<CharacterClass>();
        knightClass.Number = (byte)CharacterClassNumber.BladeMaster;
        configuration.CharacterClasses.Add(knightClass);

        foreach (var stat in new[] { Stats.TotalStrength, Stats.TotalAgility, Stats.TotalEnergy })
        {
            knightClass.AttributeCombinations.Add(context.CreateNew<AttributeRelationship>(
                Stats.ComboBonus.GetPersistent(configuration),
                0.5f,
                stat.GetPersistent(configuration),
                InputOperator.Multiply,
                default(AttributeDefinition?),
                AggregateType.AddRaw));
        }

        // Every skill the coefficient table names has to exist, or the update would silently skip it and the
        // test would pass while the kit stayed untuned.
        foreach (var (number, _) in SkillsInitializer.BladeMasterSkillCoefficients)
        {
            AddSkill(number, 2, SkillType.DirectHit);
        }

        // Falling Slash carried a final multiplier of two for the rage fighter: the update has to replace it,
        // not stack on it.
        Skill(configuration, SkillNumber.FallingSlash).AttributeRelationships.Add(context.CreateNew<AttributeRelationship>(
            Stats.SkillFinalMultiplier.GetPersistent(configuration),
            2f,
            Stats.SkillMultiplier.GetPersistent(configuration),
            InputOperator.Maximum,
            default(AttributeDefinition?),
            AggregateType.AddRaw));

        var twisting = Skill(configuration, SkillNumber.TwistingSlash);
        twisting.SkillType = SkillType.AreaSkillAutomaticHits;
        twisting.AreaSkillSettings = context.CreateNew<AreaSkillSettings>();

        Skill(configuration, SkillNumber.RagefulBlow).SkillType = SkillType.AreaSkillAutomaticHits;

        var destruction = Skill(configuration, SkillNumber.StrikeofDestruction);
        destruction.SkillType = SkillType.AreaSkillAutomaticHits;
        destruction.Range = 5;

        return configuration;

        void AddSkill(SkillNumber number, short range, SkillType skillType)
        {
            var skill = context.CreateNew<Skill>();
            skill.Number = (short)number;
            skill.Name = number.ToString();
            skill.Range = range;
            skill.SkillType = skillType;
            skill.QualifiedCharacters.Add(knightClass);
            configuration.Skills.Add(skill);
        }
    }
}
