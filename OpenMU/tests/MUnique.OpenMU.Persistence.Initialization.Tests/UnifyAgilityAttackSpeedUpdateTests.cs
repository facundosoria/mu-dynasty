// <copyright file="UnifyAgilityAttackSpeedUpdateTests.cs" company="MUnique">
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
/// Tests the update which makes every character class scale attack speed from agility the same way, on a
/// database which already exists with the old, per-class factors.
/// </summary>
[TestFixture]
internal class UnifyAgilityAttackSpeedUpdateTests
{
    /// <summary>
    /// The factor every class should end up with: it maps the server-enforced character-stat limit of 65,000
    /// to an attack speed of 500.
    /// </summary>
    private const float ExpectedFactor = 500f / 65000f;

    /// <summary>
    /// Verifies the update is registered under its own version and against the Season 6 data.
    /// </summary>
    [Test]
    public void UpdateIsRegisteredUnderItsOwnVersion()
    {
        var update = new UnifyAgilityAttackSpeedPlugInSeason6();

        Assert.Multiple(() =>
        {
            Assert.That(update.Key, Is.EqualTo(new Guid("2B2F7002-8121-4F8C-B01E-BF80BE80BD03")));
            Assert.That(update.DataInitializationKey, Is.EqualTo(VersionSeasonSix.DataInitialization.Id));
        });
    }

    /// <summary>
    /// Every class' old, differing agility-to-attack-speed factor gets replaced by the same one, so that all of
    /// them reach the same attack speed at the same agility.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateUnifiesTheFactorForEveryClassAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        using var context = contextProvider.CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new UnifyAgilityAttackSpeedPlugInSeason6().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            foreach (var characterClass in configuration.CharacterClasses)
            {
                var relationship = characterClass.AttributeCombinations.FirstOrDefault(
                    r => r.TargetAttribute?.Id == Stats.AttackSpeed.Id && r.InputAttribute?.Id == Stats.TotalAgility.Id);

                Assert.That(relationship, Is.Not.Null, $"{(CharacterClassNumber)characterClass.Number} is missing its agility-to-attack-speed relationship.");
                Assert.That(
                    relationship!.InputOperand,
                    Is.EqualTo(ExpectedFactor).Within(0.0001f),
                    $"{(CharacterClassNumber)characterClass.Number} should scale attack speed from agility the same way as every other class.");
            }
        });
    }

    /// <summary>
    /// At the server-enforced character-stat limit of 65,000, agility alone must give exactly 500 attack speed,
    /// no matter which class is asking.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask MaximumAgilityYieldsFiveHundredAttackSpeedAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        using var context = contextProvider.CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new UnifyAgilityAttackSpeedPlugInSeason6().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        foreach (var characterClass in configuration.CharacterClasses)
        {
            var relationship = characterClass.AttributeCombinations.First(
                r => r.TargetAttribute?.Id == Stats.AttackSpeed.Id && r.InputAttribute?.Id == Stats.TotalAgility.Id);

            Assert.That(65000f * relationship.InputOperand, Is.EqualTo(500f).Within(0.01f));
        }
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

        await new UnifyAgilityAttackSpeedPlugInSeason6().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await new UnifyAgilityAttackSpeedPlugInSeason6().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        foreach (var characterClass in configuration.CharacterClasses)
        {
            Assert.That(
                characterClass.AttributeCombinations.Count(
                    r => r.TargetAttribute?.Id == Stats.AttackSpeed.Id && r.InputAttribute?.Id == Stats.TotalAgility.Id),
                Is.EqualTo(1),
                "A second relationship would double the agility contribution to attack speed.");
        }
    }

    private static GameConfiguration CreateConfiguration(IContext context)
    {
        var configuration = context.CreateNew<GameConfiguration>();

        AttributeDefinition[] stats =
        [
            Stats.AttackSpeed,
            Stats.TotalAgility,
        ];

        foreach (var stat in stats)
        {
            configuration.Attributes.Add(context.CreateNew<AttributeDefinition>(stat.Id, stat.Designation, stat.Description));
        }

        // One class per old factor (1/15, 1/10, 1/20, 1/50, 1/9), so the update has to touch every one of them.
        var classesWithOldFactors = new (CharacterClassNumber Number, float OldFactor)[]
        {
            (CharacterClassNumber.DarkKnight, 1.0f / 15),
            (CharacterClassNumber.DarkLord, 1.0f / 10),
            (CharacterClassNumber.DarkWizard, 1.0f / 20),
            (CharacterClassNumber.FairyElf, 1.0f / 50),
            (CharacterClassNumber.MagicGladiator, 1.0f / 15),
            (CharacterClassNumber.RageFighter, 1.0f / 9),
            (CharacterClassNumber.Summoner, 1.0f / 20),
        };

        foreach (var (number, oldFactor) in classesWithOldFactors)
        {
            var characterClass = context.CreateNew<CharacterClass>();
            characterClass.Number = (byte)number;
            configuration.CharacterClasses.Add(characterClass);

            var relationship = context.CreateNew<AttributeRelationship>();
            relationship.TargetAttribute = Stats.AttackSpeed.GetPersistent(configuration);
            relationship.InputAttribute = Stats.TotalAgility.GetPersistent(configuration);
            relationship.InputOperator = InputOperator.Multiply;
            relationship.InputOperand = oldFactor;
            characterClass.AttributeCombinations.Add(relationship);
        }

        return configuration;
    }
}
