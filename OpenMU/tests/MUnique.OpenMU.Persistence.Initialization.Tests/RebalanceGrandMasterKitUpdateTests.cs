// <copyright file="RebalanceGrandMasterKitUpdateTests.cs" company="MUnique">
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
/// Tests the update which re-cuts and re-tunes the wizard's kit on a database which already exists.
/// </summary>
[TestFixture]
internal class RebalanceGrandMasterKitUpdateTests
{
    /// <summary>
    /// Verifies the update is registered under its own key and against the Season 6 data.
    /// </summary>
    [Test]
    public void UpdateIsRegisteredUnderItsOwnKey()
    {
        var update = new RebalanceGrandMasterKitPlugIn();

        Assert.Multiple(() =>
        {
            Assert.That(update.Key, Is.EqualTo(new Guid("7C3E5A19-46D2-4B87-9F10-2D64A8EC3B57")));
            Assert.That(update.DataInitializationKey, Is.EqualTo(DataInitialization.Id));
        });
    }

    /// <summary>
    /// Verifies Blast, and the master skills which replace it, stop spilling onto the neighbours. Contracted at
    /// 30 seconds against the 45, 55 and 60 of the area skills, a spreading Blast would mean nobody ever presses
    /// one of those.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateMakesBlastSingleTargetAsync()
    {
        using var context = new InMemoryPersistenceContextProvider().CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new RebalanceGrandMasterKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        SkillNumber[] blast =
        [
            SkillNumber.Cometfall,
            SkillNumber.BlastStrengthener,
            SkillNumber.BlastStrengthenerDuelMaster,
        ];

        Assert.Multiple(() =>
        {
            foreach (var number in blast)
            {
                Assert.That(Skill(configuration, number).SkillType, Is.EqualTo(SkillType.AreaSkillExplicitTarget), $"{number} has to hit only the target the player picked.");
            }

            Assert.That(Skill(configuration, SkillNumber.Decay).SkillType, Is.EqualTo(SkillType.AreaSkillAutomaticHits), "Decay is one of the three which still spread.");
            Assert.That(Skill(configuration, SkillNumber.IceStorm).SkillType, Is.EqualTo(SkillType.AreaSkillAutomaticHits), "Ice Storm is one of the three which still spread.");
            Assert.That(Skill(configuration, SkillNumber.EvilSpirit).SkillType, Is.EqualTo(SkillType.AreaSkillAutomaticHits), "Evil Spirit is one of the three which still spread.");
        });
    }

    /// <summary>
    /// Verifies the hit chance of Evil Spirit, Twister and Flame stops decaying with the distance, on the base
    /// skills and on the master versions which replace them.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateRemovesTheDistanceFalloffAsync()
    {
        using var context = new InMemoryPersistenceContextProvider().CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new RebalanceGrandMasterKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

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

        Assert.Multiple(() =>
        {
            foreach (var number in withFalloff)
            {
                Assert.That(
                    Skill(configuration, number).AreaSkillSettings!.HitChancePerDistanceMultiplier,
                    Is.EqualTo(1.0f).Within(0.0001f),
                    $"{number} must not lose hit chance with the distance any more.");
            }
        });
    }

    /// <summary>
    /// Verifies every attack skill of the class ends up with exactly one damage coefficient, and with the value
    /// the measurement settled on. Two of them would be summed over the same attribute and cancel the tuning
    /// without anything failing.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateGivesEachSkillItsCoefficientOnceAsync()
    {
        using var context = new InMemoryPersistenceContextProvider().CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new RebalanceGrandMasterKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            foreach (var (number, coefficient) in SkillsInitializer.GrandMasterSkillCoefficients)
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
    /// A database which already ran the update must not get a second copy of anything, because re-running an
    /// update is what happens whenever a version number has to move.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateIsIdempotentAsync()
    {
        using var context = new InMemoryPersistenceContextProvider().CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new RebalanceGrandMasterKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await new RebalanceGrandMasterKitPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var blast = Skill(configuration, SkillNumber.Cometfall);

        Assert.Multiple(() =>
        {
            Assert.That(
                blast.AttributeRelationships.Count(r => r.TargetAttribute?.Id == Stats.SkillFinalMultiplier.Id),
                Is.EqualTo(1),
                "A second coefficient would double the damage of the skill.");
            Assert.That(blast.SkillType, Is.EqualTo(SkillType.AreaSkillExplicitTarget));
            Assert.That(
                Skill(configuration, SkillNumber.EvilSpirit).AreaSkillSettings!.HitChancePerDistanceMultiplier,
                Is.EqualTo(1.0f).Within(0.0001f));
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
        ];

        foreach (var stat in stats)
        {
            configuration.Attributes.Add(context.CreateNew<AttributeDefinition>(stat.Id, stat.Designation, stat.Description));
        }

        var wizardClass = context.CreateNew<CharacterClass>();
        wizardClass.Number = (byte)CharacterClassNumber.GrandMaster;
        configuration.CharacterClasses.Add(wizardClass);

        // Every skill the coefficient table names has to exist, or the update would silently skip it and the
        // test would pass while the kit stayed untuned.
        foreach (var (number, _) in SkillsInitializer.GrandMasterSkillCoefficients)
        {
            AddSkill(number);
        }

        Skill(configuration, SkillNumber.Cometfall).Range = 3;
        Skill(configuration, SkillNumber.Cometfall).SkillType = SkillType.AreaSkillAutomaticHits;
        Skill(configuration, SkillNumber.BlastStrengthener).SkillType = SkillType.AreaSkillAutomaticHits;
        Skill(configuration, SkillNumber.BlastStrengthenerDuelMaster).SkillType = SkillType.AreaSkillAutomaticHits;

        Skill(configuration, SkillNumber.Decay).SkillType = SkillType.AreaSkillAutomaticHits;
        Skill(configuration, SkillNumber.IceStorm).SkillType = SkillType.AreaSkillAutomaticHits;

        // The old decaying hit chances, exactly as a database from before this change carries them.
        SetFalloff(SkillNumber.EvilSpirit, 0.7f);
        SetFalloff(SkillNumber.EvilSpiritStreng, 0.7f);
        SetFalloff(SkillNumber.EvilSpiritStrengthenerDuelMaster, 0.7f);
        SetFalloff(SkillNumber.Twister, 0.7f);
        SetFalloff(SkillNumber.Flame, 0.5f);
        SetFalloff(SkillNumber.FlameStrengthener, 0.5f);
        SetFalloff(SkillNumber.FlameStrengthenerDuelMaster, 0.5f);

        return configuration;

        void AddSkill(SkillNumber number)
        {
            var skill = context.CreateNew<Skill>();
            skill.Number = (short)number;
            skill.Name = number.ToString();
            skill.Range = 6;
            skill.SkillType = SkillType.DirectHit;
            skill.QualifiedCharacters.Add(wizardClass);
            configuration.Skills.Add(skill);
        }

        void SetFalloff(SkillNumber number, float multiplier)
        {
            var skill = Skill(configuration, number);
            skill.SkillType = SkillType.AreaSkillAutomaticHits;
            skill.AreaSkillSettings = context.CreateNew<AreaSkillSettings>();
            skill.AreaSkillSettings.HitChancePerDistanceMultiplier = multiplier;
        }
    }
}
