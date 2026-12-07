// <copyright file="RemoveWeaponSkillsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.Persistence.Initialization.CharacterClasses;
using MUnique.OpenMU.Persistence.Initialization.Items;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Turns the skills which used to be attached to a weapon into skills which are learned from an orb.
/// </summary>
/// <remarks>
/// Equipping a weapon used to hand out a skill: every bow gave Triple Shot, every scepter Force Wave, and so
/// on for eighty-two weapons in total. Which skills a character could use was therefore decided by the gear
/// it happened to be holding, not by anything the player chose, and a skill could be lost simply by swapping
/// weapons.
/// <para>
/// This update moves those skills to the mechanism the game already had for exactly this - the orbs - and
/// stops the weapons from granting them. The Summoner books are deliberately left alone: they are the only
/// group 5 items which carry a skill, and both the client and
/// <c>ItemExtensions.CalculateBookEnergyRequirement</c> identify a book by exactly that.
/// </para>
/// <para>
/// Existing characters would lose whatever their weapon was giving them, so every character is granted the
/// orphaned skills its class qualifies for. The grant is deliberately not gated on level: a character could
/// legitimately be holding a borrowed high tier weapon at any level, and silently taking a skill away is a
/// worse failure than handing one out early. Items which claim a skill their definition no longer has get
/// that flag cleared, so the client stops showing a "+Skill" suffix which does nothing and the merchant
/// stops charging for it.
/// </para>
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("9F2C6A1E-3B47-4D08-A5E2-7C1B9D6F4A83")]
public class RemoveWeaponSkillsUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Remove weapon skills";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Weapons don't grant a skill on equip anymore. Every skill which used to come attached to a weapon can be learned from a new orb instead, Multi-Shot becomes available to all elves, and existing characters are granted the skills their class used to get from its gear.";

    /// <summary>
    /// The skills which stop coming attached to a weapon. Each of them gets an orb in <see cref="Orbs"/>.
    /// </summary>
    private static readonly SkillNumber[] OrphanedSkills =
    {
        SkillNumber.FallingSlash,
        SkillNumber.Lunge,
        SkillNumber.Uppercut,
        SkillNumber.Cyclone,
        SkillNumber.Slash,
        SkillNumber.TripleShot,
        SkillNumber.ForceWave,
        SkillNumber.KillingBlow,
        SkillNumber.BeastUppercut,
        SkillNumber.PowerSlash,
        SkillNumber.PhoenixShot,
    };

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 08, 18, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        new Orbs(context, gameConfiguration).AddLearnableWeaponSkillOrbs();

        this.SellNewOrbsAtTheMerchants(context, gameConfiguration);
        this.AllowMultiShotForAllElves(gameConfiguration);
        this.DetachSkillsFromWeapons(gameConfiguration);

        await this.GrantOrphanedSkillsToExistingCharactersAsync(context, gameConfiguration).ConfigureAwait(false);
        await this.ClearStaleSkillFlagsAsync(context).ConfigureAwait(false);
    }

    /// <summary>
    /// Puts the orbs a character needs in order to attack at all into the two merchants which already sell
    /// orbs, so that a freshly created character can get them without waiting for a drop.
    /// </summary>
    private void SellNewOrbsAtTheMerchants(IContext context, GameConfiguration gameConfiguration)
    {
        // Pasi the Mage (254) already sells the Orb of Impale and the Orb of Twisting Slash on the same row.
        this.AddOrbToStore(context, gameConfiguration, 254, 8, 75);   // Orb of Falling Slash
        this.AddOrbToStore(context, gameConfiguration, 254, 9, 76);   // Orb of Lunge
        this.AddOrbToStore(context, gameConfiguration, 254, 10, 77);  // Orb of Uppercut
        this.AddOrbToStore(context, gameConfiguration, 254, 11, 78);  // Orb of Cyclone
        this.AddOrbToStore(context, gameConfiguration, 254, 12, 79);  // Orb of Slash
        this.AddOrbToStore(context, gameConfiguration, 254, 13, 81);  // Orb of Force Wave
        this.AddOrbToStore(context, gameConfiguration, 254, 14, 82);  // Orb of Killing Blow

        // Elf Lala (242) sells the elf buff orbs and the arrows.
        this.AddOrbToStore(context, gameConfiguration, 242, 103, 80); // Orb of Triple Shot
    }

    private void AddOrbToStore(IContext context, GameConfiguration gameConfiguration, short merchantNumber, byte itemSlot, byte orbNumber)
    {
        if (gameConfiguration.Monsters.FirstOrDefault(m => m.Number == merchantNumber)?.MerchantStore is not { } store)
        {
            return;
        }

        if (gameConfiguration.Items.FirstOrDefault(item => item.Group == (int)ItemGroups.Orbs && item.Number == orbNumber) is not { } definition)
        {
            return;
        }

        if (store.Items.Any(item => item.ItemSlot == itemSlot || item.Definition == definition))
        {
            return;
        }

        var orb = context.CreateNew<Item>();
        orb.Definition = definition;
        orb.Durability = definition.Durability;
        orb.ItemSlot = itemSlot;
        store.Items.Add(orb);
    }

    /// <summary>
    /// Multi-Shot was limited to the Muse Elf and the High Elf. It is one of the two skills the elf kit is
    /// built around, so every elf has to be able to learn it.
    /// </summary>
    private void AllowMultiShotForAllElves(GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Skills.FirstOrDefault(skill => skill.Number == (short)SkillNumber.MultiShot) is not { } multiShot)
        {
            return;
        }

        foreach (var characterClass in gameConfiguration.DetermineCharacterClasses(CharacterClasses.AllElfs))
        {
            if (!multiShot.QualifiedCharacters.Contains(characterClass))
            {
                multiShot.QualifiedCharacters.Add(characterClass);
            }
        }
    }

    /// <summary>
    /// Clears the skill of every weapon definition. Groups 0 to 4 are the weapons; group 5 is left alone
    /// because of the Summoner books, and the later groups because of the Horn of Dinorant.
    /// </summary>
    private void DetachSkillsFromWeapons(GameConfiguration gameConfiguration)
    {
        var weapons = gameConfiguration.Items
            .Where(item => item.Group <= (int)ItemGroups.Bows && item.Skill is not null)
            .ToList();

        foreach (var weapon in weapons)
        {
            weapon.Skill = null;
        }
    }

    private async ValueTask GrantOrphanedSkillsToExistingCharactersAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var skills = OrphanedSkills
            .Select(number => gameConfiguration.Skills.FirstOrDefault(skill => skill.Number == (short)number))
            .Where(skill => skill is not null)
            .Select(skill => skill!)
            .ToList();

        if (skills.Count == 0)
        {
            return;
        }

        var characters = await context.GetAsync<Character>().ConfigureAwait(false);
        foreach (var character in characters)
        {
            if (character.CharacterClass is not { } characterClass)
            {
                continue;
            }

            foreach (var skill in skills)
            {
                if (!skill.QualifiedCharacters.Any(c => c.Number == characterClass.Number))
                {
                    continue;
                }

                if (character.LearnedSkills.Any(learned => learned.Skill?.Number == skill.Number))
                {
                    continue;
                }

                var entry = context.CreateNew<SkillEntry>();
                entry.Skill = skill;
                entry.Level = 0;
                character.LearnedSkills.Add(entry);
            }
        }
    }

    /// <summary>
    /// Clears <see cref="Item.HasSkill"/> on every item whose definition no longer has a skill. Otherwise the
    /// client keeps showing a "+Skill" suffix which grants nothing, and the price calculation keeps charging
    /// two and a half times the base price for it.
    /// </summary>
    private async ValueTask ClearStaleSkillFlagsAsync(IContext context)
    {
        var items = await context.GetAsync<Item>().ConfigureAwait(false);
        foreach (var item in items)
        {
            if (item.HasSkill && item.Definition?.Skill is null)
            {
                item.HasSkill = false;
            }
        }
    }
}
