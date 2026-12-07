// <copyright file="RemoveWeaponSkillsUpdateTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.Persistence.Initialization.CharacterClasses;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests that weapons stop granting a skill on equip and that every skill which used to come attached to one
/// can be learned from an orb instead - both in a freshly initialized database and through the update which
/// brings an existing one in line.
/// </summary>
[TestFixture]
internal class RemoveWeaponSkillsUpdateTests
{
    private const int OrbGroup = 12;
    private const int StaffGroup = 5;

    /// <summary>
    /// The skills which used to come attached to a weapon, and the orb which teaches each of them now.
    /// </summary>
    private static readonly (SkillNumber Skill, byte OrbNumber)[] OrphanedSkills =
    {
        (SkillNumber.FallingSlash, 75),
        (SkillNumber.Lunge, 76),
        (SkillNumber.Uppercut, 77),
        (SkillNumber.Cyclone, 78),
        (SkillNumber.Slash, 79),
        (SkillNumber.TripleShot, 80),
        (SkillNumber.ForceWave, 81),
        (SkillNumber.KillingBlow, 82),
        (SkillNumber.BeastUppercut, 83),
        (SkillNumber.PowerSlash, 84),
        (SkillNumber.PhoenixShot, 85),
    };

    /// <summary>
    /// Verifies the update is registered under the expected version and for the right data initialization.
    /// </summary>
    [Test]
    public void UpdateIsRegisteredForSeason6()
    {
        var update = new RemoveWeaponSkillsUpdatePlugIn();

        Assert.That(update.Key, Is.EqualTo(new Guid("9F2C6A1E-3B47-4D08-A5E2-7C1B9D6F4A83")));
        Assert.That(update.DataInitializationKey, Is.EqualTo(VersionSeasonSix.DataInitialization.Id));
    }

    /// <summary>
    /// No weapon may hand out a skill on equip anymore. The Summoner books are the deliberate exception:
    /// they are the only group 5 items which carry a skill, and both the client and
    /// <c>ItemExtensions.CalculateBookEnergyRequirement</c> identify a book by exactly that.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask OnlyTheSummonerBooksStillCarryASkillAsync()
    {
        var (_, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);

        var weaponsWithSkill = configuration.Items
            .Where(item => item.Group <= 5 && item.Skill is not null)
            .ToList();

        Assert.Multiple(() =>
        {
            Assert.That(weaponsWithSkill, Has.Count.EqualTo(3), "Only the three Summoner books may keep a skill.");
            foreach (var book in weaponsWithSkill)
            {
                Assert.That(book.Group, Is.EqualTo(StaffGroup), $"{book.Name} is not a book.");
            }
        });
    }

    /// <summary>
    /// Every orphaned skill needs an orb, otherwise it becomes unreachable.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask EveryOrphanedSkillHasAnOrbAsync()
    {
        var (_, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            foreach (var (skill, orbNumber) in OrphanedSkills)
            {
                var orb = configuration.Items.FirstOrDefault(item => item.Group == OrbGroup && item.Number == orbNumber);
                Assert.That(orb, Is.Not.Null, $"There is no orb {orbNumber} for {skill}.");
                Assert.That(orb!.Skill?.Number, Is.EqualTo((short)skill), $"Orb {orb.Name} teaches the wrong skill.");
                Assert.That(orb.QualifiedCharacters, Is.Not.Empty, $"Nobody can use {orb.Name}.");
            }
        });
    }

    /// <summary>
    /// A character which can use the orb has to be allowed to use the skill it teaches, and the other way
    /// around. A mismatch means the orb is either unusable or teaches a skill the class can never cast.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask OrbAndSkillAgreeOnWhoQualifiesAsync()
    {
        var (_, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            foreach (var (skillNumber, orbNumber) in OrphanedSkills)
            {
                var orb = configuration.Items.First(item => item.Group == OrbGroup && item.Number == orbNumber);
                var skill = configuration.Skills.First(s => s.Number == (short)skillNumber);

                foreach (var characterClass in orb.QualifiedCharacters)
                {
                    Assert.That(
                        skill.QualifiedCharacters.Any(c => c.Number == characterClass.Number),
                        Is.True,
                        $"{characterClass.Name} can consume {orb.Name} but cannot use {skill.Name}.");
                }
            }
        });
    }

    /// <summary>
    /// A freshly created character starts without a single skill, so the ones it needs in order to attack -
    /// among them the five the Blade Knight combo is built from - have to be buyable, not drop-only.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask TheStarterOrbsAreSoldByAMerchantAsync()
    {
        var (_, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);

        var soldOrbNumbers = configuration.Monsters
            .Where(monster => monster.MerchantStore is not null)
            .SelectMany(monster => monster.MerchantStore!.Items)
            .Where(item => item.Definition?.Group == OrbGroup)
            .Select(item => item.Definition!.Number)
            .ToHashSet();

        Assert.Multiple(() =>
        {
            foreach (var orbNumber in new byte[] { 75, 76, 77, 78, 79, 80, 81, 82 })
            {
                Assert.That(soldOrbNumbers, Does.Contain(orbNumber), $"Orb {orbNumber} is not sold anywhere.");
            }
        });
    }

    /// <summary>
    /// Every step of the Blade Knight combo has to be learnable, otherwise the combo can never trigger.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask EveryComboStepIsLearnableAsync()
    {
        var (_, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);

        var comboSkills = configuration.CharacterClasses
            .Where(c => c.ComboDefinition is not null)
            .SelectMany(c => c.ComboDefinition!.Steps)
            .Select(step => step.Skill)
            .Where(skill => skill is not null)
            .Select(skill => skill!.Number)
            .Distinct()
            .ToList();

        var learnableSkills = configuration.Items
            .Where(item => item.Skill is not null)
            .Select(item => item.Skill!.Number)
            .ToHashSet();

        Assert.Multiple(() =>
        {
            Assert.That(comboSkills, Is.Not.Empty, "There should be a combo defined.");
            foreach (var skillNumber in comboSkills)
            {
                Assert.That(
                    learnableSkills,
                    Does.Contain(skillNumber),
                    $"Combo step {configuration.Skills.First(s => s.Number == skillNumber).Name} cannot be learned from any item.");
            }
        });
    }

    /// <summary>
    /// Multi-Shot is one of the two skills the elf kit is built around, so it can't stay limited to the Muse
    /// Elf and the High Elf.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask EveryElfCanUseMultiShotAsync()
    {
        var (_, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);

        AssertEveryElfQualifiesForMultiShot(configuration);
    }

    /// <summary>
    /// Verifies that the update brings an existing database to the same place a fresh one starts at: no skill
    /// on the weapons, an orb for each orphaned skill, and Multi-Shot open to every elf.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateReachesTheSameStateAsTheInitializerAsync()
    {
        var (context, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);
        RollBackToTheOldWeaponSkills(configuration);

        await new RemoveWeaponSkillsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            var weaponsWithSkill = configuration.Items.Where(item => item.Group <= 5 && item.Skill is not null).ToList();
            Assert.That(weaponsWithSkill, Has.Count.EqualTo(3), "Only the three Summoner books may keep a skill.");

            foreach (var (skill, orbNumber) in OrphanedSkills)
            {
                var orb = configuration.Items.FirstOrDefault(item => item.Group == OrbGroup && item.Number == orbNumber);
                Assert.That(orb?.Skill?.Number, Is.EqualTo((short)skill), $"Orb {orbNumber} is missing or teaches the wrong skill.");
            }
        });

        AssertEveryElfQualifiesForMultiShot(configuration);
    }

    /// <summary>
    /// Applying the update twice must not duplicate an orb, a merchant entry or a learned skill.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateIsIdempotentAsync()
    {
        var (context, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);
        RollBackToTheOldWeaponSkills(configuration);

        await new RemoveWeaponSkillsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        var orbCount = configuration.Items.Count(item => item.Group == OrbGroup);
        var storeItemCount = configuration.Monsters.Where(m => m.MerchantStore is not null).Sum(m => m.MerchantStore!.Items.Count);

        await new RemoveWeaponSkillsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(configuration.Items.Count(item => item.Group == OrbGroup), Is.EqualTo(orbCount));
            Assert.That(configuration.Monsters.Where(m => m.MerchantStore is not null).Sum(m => m.MerchantStore!.Items.Count), Is.EqualTo(storeItemCount));
        });
    }

    /// <summary>
    /// An existing character would lose whatever its weapon was giving it, so the update has to hand the
    /// orphaned skills of its class over as learned skills.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask ExistingCharactersKeepTheSkillsTheirGearUsedToGiveAsync()
    {
        var (context, configuration) = await CreateSeason6ConfigurationAsync(withTestAccounts: true).ConfigureAwait(false);
        RollBackToTheOldWeaponSkills(configuration);

        var characters = (await context.GetAsync<Character>().ConfigureAwait(false)).ToList();
        Assert.That(characters, Is.Not.Empty, "The test accounts should provide characters to migrate.");

        await new RemoveWeaponSkillsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            foreach (var character in characters.Where(c => c.CharacterClass is not null))
            {
                foreach (var (skillNumber, _) in OrphanedSkills)
                {
                    var skill = configuration.Skills.First(s => s.Number == (short)skillNumber);
                    if (!skill.QualifiedCharacters.Any(c => c.Number == character.CharacterClass!.Number))
                    {
                        continue;
                    }

                    Assert.That(
                        character.LearnedSkills.Count(learned => learned.Skill?.Number == skill.Number),
                        Is.EqualTo(1),
                        $"{character.Name} ({character.CharacterClass!.Name}) should have learned {skill.Name} exactly once.");
                }
            }
        });
    }

    /// <summary>
    /// An item which claims a skill its definition no longer has would show a "+Skill" suffix which grants
    /// nothing and would be priced as if it did.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask NoItemClaimsASkillItsDefinitionDoesNotHaveAsync()
    {
        var (context, configuration) = await CreateSeason6ConfigurationAsync(withTestAccounts: true).ConfigureAwait(false);
        RollBackToTheOldWeaponSkills(configuration);

        await new RemoveWeaponSkillsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var items = await context.GetAsync<Item>().ConfigureAwait(false);
        var stale = items.Where(item => item.HasSkill && item.Definition?.Skill is null).ToList();

        Assert.That(stale, Is.Empty, $"{stale.Count} items still claim a skill their definition does not have.");
    }

    private static void AssertEveryElfQualifiesForMultiShot(GameConfiguration configuration)
    {
        var multiShot = configuration.Skills.First(s => s.Number == (short)SkillNumber.MultiShot);
        var elves = configuration.DetermineCharacterClasses(CharacterClasses.AllElfs).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(elves, Has.Count.EqualTo(3), "There should be three elf classes.");
            foreach (var elf in elves)
            {
                Assert.That(
                    multiShot.QualifiedCharacters.Any(c => c.Number == elf.Number),
                    Is.True,
                    $"{elf.Name} cannot use Multi-Shot.");
            }
        });
    }

    /// <summary>
    /// Puts the configuration back into the shape an existing database is in: the weapons carry their skill,
    /// the new orbs don't exist and Multi-Shot is limited to the Muse Elf and the High Elf.
    /// </summary>
    private static void RollBackToTheOldWeaponSkills(GameConfiguration configuration)
    {
        foreach (var (skillNumber, orbNumber) in OrphanedSkills)
        {
            var orb = configuration.Items.FirstOrDefault(item => item.Group == OrbGroup && item.Number == orbNumber);
            if (orb is not null)
            {
                configuration.Items.Remove(orb);
            }

            foreach (var store in configuration.Monsters.Where(m => m.MerchantStore is not null).Select(m => m.MerchantStore!))
            {
                foreach (var storeItem in store.Items.Where(item => item.Definition == orb).ToList())
                {
                    store.Items.Remove(storeItem);
                }
            }

            var skill = configuration.Skills.First(s => s.Number == (short)skillNumber);
            foreach (var weapon in WeaponsOf(configuration, skillNumber))
            {
                weapon.Skill = skill;
            }
        }

        var multiShot = configuration.Skills.First(s => s.Number == (short)SkillNumber.MultiShot);
        foreach (var fairyElf in multiShot.QualifiedCharacters
                     .Where(c => c.Number == (byte)CharacterClassNumber.FairyElf)
                     .ToList())
        {
            multiShot.QualifiedCharacters.Remove(fairyElf);
        }
    }

    /// <summary>
    /// The weapon definitions which used to carry the given skill, identified by the classification the skill
    /// number still stands for in <c>Weapons.cs</c>.
    /// </summary>
    private static IEnumerable<ItemDefinition> WeaponsOf(GameConfiguration configuration, SkillNumber skillNumber)
    {
        return skillNumber switch
        {
            SkillNumber.TripleShot => configuration.Items.Where(i => i.Group == 4 && i.Height > 1),
            SkillNumber.ForceWave => configuration.Items.Where(i => i.Group == 2 && i.Number >= 8),
            _ => configuration.Items.Where(i => i.Group == 0 && i.Number < 4),
        };
    }

    /// <param name="withTestAccounts">
    /// Whether to create the test accounts. They are what gives the character and item sweeps of the update
    /// something to actually work on, so the tests which exercise those need them.
    /// </param>
    private static async ValueTask<(IContext Context, GameConfiguration Configuration)> CreateSeason6ConfigurationAsync(bool withTestAccounts = false)
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, withTestAccounts).ConfigureAwait(false);
        var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        return (context, configuration);
    }
}
