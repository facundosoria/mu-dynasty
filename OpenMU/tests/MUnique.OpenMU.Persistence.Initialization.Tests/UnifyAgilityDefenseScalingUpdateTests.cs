// <copyright file="UnifyAgilityDefenseScalingUpdateTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.CharacterClasses;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the update which makes every character class scale armor, PvE defense rate and PvP defense rate from
/// agility the same way, on a database which already exists with the old, per-class factors.
/// </summary>
[TestFixture]
internal class UnifyAgilityDefenseScalingUpdateTests
{
    private const float ExpectedDefenseFactor = 1.0f / 3;

    private const float ExpectedDefenseRatePvpFactor = 0.5f;

    private const float ExpectedLevelToDefenseRatePvpFactor = 2f;

    /// <summary>
    /// Verifies the update is registered under its own version and against the Season 6 data.
    /// </summary>
    [Test]
    public void UpdateIsRegisteredUnderItsOwnVersion()
    {
        var update = new UnifyAgilityDefenseScalingPlugInSeason6();

        Assert.Multiple(() =>
        {
            Assert.That(update.Key, Is.EqualTo(new Guid("5E5CA335-B454-421B-AF41-E2B3EB13F006")));
            Assert.That(update.DataInitializationKey, Is.EqualTo(VersionSeasonSix.DataInitialization.Id));
        });
    }

    /// <summary>
    /// Every class' old, differing agility factor for armor and PvE/PvP defense rate gets replaced by the same
    /// one, including the summoner, whose armor is routed through an intermediate "stats defense" attribute.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateUnifiesTheFactorForEveryClassAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        using var context = contextProvider.CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new UnifyAgilityDefenseScalingPlugInSeason6().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            foreach (var characterClass in configuration.CharacterClasses)
            {
                var classNumber = (CharacterClassNumber)characterClass.Number;

                var defenseRatePvm = characterClass.AttributeCombinations.FirstOrDefault(
                    r => r.TargetAttribute?.Id == Stats.DefenseRatePvm.Id && r.InputAttribute?.Id == Stats.TotalAgility.Id);
                Assert.That(defenseRatePvm, Is.Not.Null, $"{classNumber} is missing its agility-to-defense-rate-pvm relationship.");
                Assert.That(defenseRatePvm!.InputOperand, Is.EqualTo(ExpectedDefenseFactor).Within(0.0001f), $"{classNumber} PvE defense rate.");

                var defenseRatePvp = characterClass.AttributeCombinations.FirstOrDefault(
                    r => r.TargetAttribute?.Id == Stats.DefenseRatePvp.Id && r.InputAttribute?.Id == Stats.TotalAgility.Id);
                Assert.That(defenseRatePvp, Is.Not.Null, $"{classNumber} is missing its agility-to-defense-rate-pvp relationship.");
                Assert.That(defenseRatePvp!.InputOperand, Is.EqualTo(ExpectedDefenseRatePvpFactor).Within(0.0001f), $"{classNumber} PvP defense rate.");

                // DefenseBase itself is fed directly by agility for most classes, and via an intermediate
                // attribute for the summoner - either way, whatever relationship agility ultimately reaches
                // DefenseBase through must carry the unified factor.
                var defenseBaseRelationship = characterClass.AttributeCombinations.First(r => r.TargetAttribute?.Id == Stats.DefenseBase.Id);
                var agilityRelationship = defenseBaseRelationship.InputAttribute?.Id == Stats.TotalAgility.Id
                    ? defenseBaseRelationship
                    : characterClass.AttributeCombinations.First(
                        r => r.TargetAttribute?.Id == defenseBaseRelationship.InputAttribute?.Id && r.InputAttribute?.Id == Stats.TotalAgility.Id);
                Assert.That(agilityRelationship.InputOperand, Is.EqualTo(ExpectedDefenseFactor).Within(0.0001f), $"{classNumber} armor.");

                var levelToDefenseRatePvp = characterClass.AttributeCombinations.FirstOrDefault(
                    r => r.TargetAttribute?.Id == Stats.DefenseRatePvp.Id && r.InputAttribute?.Id == Stats.TotalLevel.Id);
                Assert.That(levelToDefenseRatePvp, Is.Not.Null, $"{classNumber} is missing its level-to-defense-rate-pvp relationship.");
                Assert.That(
                    levelToDefenseRatePvp!.InputOperand,
                    Is.EqualTo(ExpectedLevelToDefenseRatePvpFactor).Within(0.0001f),
                    $"{classNumber} PvP defense rate from level.");
            }
        });
    }

    /// <summary>
    /// A database which already ran the update must not get its relationships duplicated. Re-running an update
    /// is what happens whenever a version number has to move.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateIsIdempotentAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        using var context = contextProvider.CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new UnifyAgilityDefenseScalingPlugInSeason6().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        var countAfterFirstRun = configuration.CharacterClasses.Sum(c => c.AttributeCombinations.Count);

        await new UnifyAgilityDefenseScalingPlugInSeason6().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        var countAfterSecondRun = configuration.CharacterClasses.Sum(c => c.AttributeCombinations.Count);

        Assert.That(countAfterSecondRun, Is.EqualTo(countAfterFirstRun), "Re-running the update must not add or duplicate any relationship.");
    }

    private static GameConfiguration CreateConfiguration(IContext context)
    {
        var configuration = context.CreateNew<GameConfiguration>();

        AttributeDefinition[] stats =
        [
            Stats.DefenseBase,
            Stats.DefenseRatePvm,
            Stats.DefenseRatePvp,
            Stats.TotalAgility,
            Stats.TotalLevel,
        ];

        foreach (var stat in stats)
        {
            configuration.Attributes.Add(context.CreateNew<AttributeDefinition>(stat.Id, stat.Designation, stat.Description));
        }

        // One class per old factor, so the update has to touch every one of them. Rage Fighter is also the one
        // class whose level-to-defense-rate-pvp factor (1.5) differs from everyone else's (2).
        var classesWithOldFactors = new (CharacterClassNumber Number, float DefenseBaseFactor, float DefenseRatePvmFactor, float DefenseRatePvpFactor, float LevelToDefenseRatePvpFactor)[]
        {
            (CharacterClassNumber.DarkKnight, 1.0f / 3, 1.0f / 3, 0.5f, 2f),
            (CharacterClassNumber.DarkLord, 1.0f / 7, 1.0f / 7, 0.5f, 2f),
            (CharacterClassNumber.DarkWizard, 0.25f, 1.0f / 3, 0.25f, 2f),
            (CharacterClassNumber.FairyElf, 1.0f / 10, 0.25f, 0.1f, 2f),
            (CharacterClassNumber.MagicGladiator, 1.0f / 5, 1.0f / 3, 0.25f, 2f),
            (CharacterClassNumber.RageFighter, 1.0f / 8, 1.0f / 10, 0.2f, 1.5f),
        };

        foreach (var (number, defenseBaseFactor, defenseRatePvmFactor, defenseRatePvpFactor, levelToDefenseRatePvpFactor) in classesWithOldFactors)
        {
            var characterClass = context.CreateNew<CharacterClass>();
            characterClass.Number = (byte)number;
            configuration.CharacterClasses.Add(characterClass);

            characterClass.AttributeCombinations.Add(CreateRelationship(context, configuration, Stats.DefenseBase, Stats.TotalAgility, defenseBaseFactor));
            characterClass.AttributeCombinations.Add(CreateRelationship(context, configuration, Stats.DefenseRatePvm, Stats.TotalAgility, defenseRatePvmFactor));
            characterClass.AttributeCombinations.Add(CreateRelationship(context, configuration, Stats.DefenseRatePvp, Stats.TotalAgility, defenseRatePvpFactor));
            characterClass.AttributeCombinations.Add(CreateRelationship(context, configuration, Stats.DefenseRatePvp, Stats.TotalLevel, levelToDefenseRatePvpFactor));
        }

        // The summoner's armor is routed through an intermediate "stats defense" attribute instead of agility directly.
        var statsDefense = context.CreateNew<AttributeDefinition>(Guid.NewGuid(), "Stats defense", string.Empty);
        configuration.Attributes.Add(statsDefense);

        var summoner = context.CreateNew<CharacterClass>();
        summoner.Number = (byte)CharacterClassNumber.Summoner;
        configuration.CharacterClasses.Add(summoner);
        summoner.AttributeCombinations.Add(CreateRelationship(context, configuration, statsDefense, Stats.TotalAgility, 1.0f / 3));
        summoner.AttributeCombinations.Add(CreateRelationship(context, configuration, Stats.DefenseBase, statsDefense, 1f));
        summoner.AttributeCombinations.Add(CreateRelationship(context, configuration, Stats.DefenseRatePvm, Stats.TotalAgility, 0.25f));
        summoner.AttributeCombinations.Add(CreateRelationship(context, configuration, Stats.DefenseRatePvp, Stats.TotalAgility, 0.5f));
        summoner.AttributeCombinations.Add(CreateRelationship(context, configuration, Stats.DefenseRatePvp, Stats.TotalLevel, 2f));

        return configuration;
    }

    private static AttributeRelationship CreateRelationship(IContext context, GameConfiguration configuration, AttributeDefinition target, AttributeDefinition input, float factor)
    {
        var relationship = context.CreateNew<AttributeRelationship>();
        relationship.TargetAttribute = target.GetPersistent(configuration);
        relationship.InputAttribute = input.GetPersistent(configuration);
        relationship.InputOperator = InputOperator.Multiply;
        relationship.InputOperand = factor;
        return relationship;
    }
}
