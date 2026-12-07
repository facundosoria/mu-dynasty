// <copyright file="AddBladeRhythmUpdateTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Attributes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.CharacterClasses;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the update which gives the magic gladiator its party buff on a database which already exists.
/// </summary>
[TestFixture]
internal class AddBladeRhythmUpdateTests
{
    /// <summary>
    /// The stat sum of the balance harness' reference character: level 400, 15 resets, a budget of 6840
    /// points, plus the stats a magic gladiator starts with.
    /// </summary>
    private const float FullStatSum = 6960f;

    /// <summary>
    /// Verifies the update is registered under its own key and against the Season 6 data.
    /// </summary>
    [Test]
    public void UpdateIsRegisteredUnderItsOwnKey()
    {
        var update = new AddBladeRhythmUpdatePlugIn();

        Assert.Multiple(() =>
        {
            Assert.That(update.Key, Is.EqualTo(new Guid("3C7D0B85-6E19-4A2F-8B41-D5E0A9C63F72")));
            Assert.That(update.DataInitializationKey, Is.EqualTo(VersionSeasonSix.DataInitialization.Id));
        });
    }

    /// <summary>
    /// Verifies the update brings everything the skill needs: the effect, the skill wired to it, the orb which
    /// teaches it, and the multiplicative speed attribute on every character class.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateAddsSkillEffectAndOrbAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        using var context = contextProvider.CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new AddBladeRhythmUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var effect = configuration.MagicEffects.FirstOrDefault(m => m.Number == (short)MagicEffectNumber.BladeRhythm);
        var skill = configuration.Skills.FirstOrDefault(s => s.Number == (short)SkillNumber.BladeRhythm);
        var orb = configuration.Items.FirstOrDefault(i => i.Group == 12 && i.Number == 86);

        Assert.Multiple(() =>
        {
            Assert.That(effect, Is.Not.Null, "The magic effect is what the client turns into the buff icon.");
            Assert.That(skill, Is.Not.Null);
            Assert.That(skill!.MagicEffectDef, Is.SameAs(effect), "Without the mapping, casting the skill does nothing.");
            Assert.That(skill.Target, Is.EqualTo(SkillTarget.ImplicitParty), "The buff has to reach the whole party from one cast.");
            Assert.That(skill.SkillType, Is.EqualTo(SkillType.Buff));
            Assert.That(orb, Is.Not.Null, "Without the orb, no magic gladiator can learn the skill.");
            Assert.That(orb!.Skill, Is.SameAs(skill));

            Assert.That(
                effect!.PowerUpDefinitions.Single().TargetAttribute?.Id,
                Is.EqualTo(Stats.AttackSpeedIncrease.Id));

            foreach (var characterClass in configuration.CharacterClasses)
            {
                Assert.That(
                    characterClass.BaseAttributeValues.Any(v => v.Definition?.Id == Stats.AttackSpeedIncrease.Id && v.Value == 1f),
                    Is.True,
                    "The multiplier must start at 1, otherwise every character in the game would attack at zero speed.");
                Assert.That(
                    characterClass.AttributeCombinations.Any(r => r.TargetAttribute?.Id == Stats.AttackSpeed.Id && r.InputAttribute?.Id == Stats.AttackSpeedIncrease.Id),
                    Is.True);
                Assert.That(
                    characterClass.AttributeCombinations.Any(r => r.TargetAttribute?.Id == Stats.MagicSpeed.Id && r.InputAttribute?.Id == Stats.AttackSpeedIncrease.Id),
                    Is.True,
                    "The magic gladiator is a hybrid, and so is the party it buffs.");
            }
        });
    }

    /// <summary>
    /// A database which already ran the update must not get a second copy of anything. Re-running an update is
    /// what happens whenever a version number has to move.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateIsIdempotentAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        using var context = contextProvider.CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new AddBladeRhythmUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await new AddBladeRhythmUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(configuration.MagicEffects.Count(m => m.Number == (short)MagicEffectNumber.BladeRhythm), Is.EqualTo(1));
            Assert.That(configuration.Skills.Count(s => s.Number == (short)SkillNumber.BladeRhythm), Is.EqualTo(1));
            Assert.That(configuration.Items.Count(i => i.Group == 12 && i.Number == 86), Is.EqualTo(1));
            Assert.That(
                configuration.CharacterClasses.First().BaseAttributeValues.Count(v => v.Definition?.Id == Stats.AttackSpeedIncrease.Id),
                Is.EqualTo(1),
                "A second base value of 1 would square the multiplier.");
        });
    }

    /// <summary>
    /// The two numbers the request is about: 30 percent at full stats, and a minute at full stats. Both are
    /// composed from a constant plus one relationship per stat, so this reproduces that sum.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask BoostAndDurationReachTheirTargetAtFullStatsAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        using var context = contextProvider.CreateNewContext();
        var configuration = CreateConfiguration(context);

        await new AddBladeRhythmUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var effect = configuration.MagicEffects.First(m => m.Number == (short)MagicEffectNumber.BladeRhythm);
        var boost = effect.PowerUpDefinitions.Single().Boost!;

        Assert.Multiple(() =>
        {
            Assert.That(Evaluate(boost, FullStatSum), Is.EqualTo(0.3f).Within(0.005f), "At full stats the buff should be worth 30% attack speed.");
            Assert.That(Evaluate(boost, 0f), Is.EqualTo(0.05f).Within(0.001f), "A magic gladiator without spent points still gets something.");
            Assert.That(Evaluate(boost, FullStatSum * 3), Is.EqualTo(0.3f), "The maximum caps the boost, no matter how geared the caster is.");

            Assert.That(Evaluate(effect.Duration!, FullStatSum), Is.EqualTo(60f).Within(1f), "At full stats the buff should last about a minute.");
            Assert.That(Evaluate(effect.Duration!, 0f), Is.EqualTo(20f).Within(0.1f));
            Assert.That(Evaluate(effect.Duration!, FullStatSum * 3), Is.EqualTo(60f), "The maximum caps the duration at one minute.");

            Assert.That(
                boost.RelatedValues.Select(r => r.InputOperand).Distinct().Count(),
                Is.EqualTo(1),
                "All four stats have to count the same, otherwise the best buffer is again the build which cannot fight.");
        });
    }

    /// <summary>
    /// Recomputes what the attribute system would compute: the constant plus every relationship, capped by the
    /// maximum. Each relationship reads one of the four stats, so an even split of the sum feeds them all.
    /// </summary>
    private static float Evaluate(PowerUpDefinitionValue value, float statSum)
    {
        var result = value.ConstantValue.Value;
        foreach (var relation in value.RelatedValues)
        {
            result += statSum / value.RelatedValues.Count * relation.InputOperand;
        }

        return value.MaximumValue is { } maximum ? Math.Min(result, maximum) : result;
    }

    private static GameConfiguration CreateConfiguration(IContext context)
    {
        var configuration = context.CreateNew<GameConfiguration>();

        AttributeDefinition[] stats =
        [
            Stats.AttackSpeed,
            Stats.MagicSpeed,
            Stats.TotalStrength,
            Stats.TotalAgility,
            Stats.TotalVitality,
            Stats.TotalEnergy,
            Stats.Level,
            Stats.CurrentMana,
            Stats.CurrentAbility,
        ];

        foreach (var stat in stats)
        {
            configuration.Attributes.Add(context.CreateNew<AttributeDefinition>(stat.Id, stat.Designation, stat.Description));
        }

        // Both magic gladiator classes have to exist: the skill qualifies for AllMGs, and that lookup throws
        // on a missing class rather than skipping it.
        foreach (var classNumber in new[] { CharacterClassNumber.MagicGladiator, CharacterClassNumber.DuelMaster })
        {
            var characterClass = context.CreateNew<CharacterClass>();
            characterClass.Number = (byte)classNumber;
            configuration.CharacterClasses.Add(characterClass);
        }

        return configuration;
    }
}
