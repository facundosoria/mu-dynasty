// <copyright file="AddWeaponRiseUpdateTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Attributes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.CharacterClasses;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the update which brings the weapon rise to servers whose database already exists. Without it, the change
/// only reaches brand new databases and an existing server sees nothing at all.
/// </summary>
[TestFixture]
internal class AddWeaponRiseUpdateTests
{
    /// <summary>
    /// Verifies the update is mandatory and registered under the expected version.
    /// </summary>
    [Test]
    public void UpdateIsMandatory()
    {
        var update = new AddWeaponRiseUpdatePlugIn();

        Assert.That(update.IsMandatory, Is.True);
        Assert.That(update.Key, Is.EqualTo(new Guid("6A1DE6BF-14F0-4C8A-9A1B-4F2BA1D0E5C7")));
        Assert.That(update.DataInitializationKey, Is.EqualTo(VersionSeasonSix.DataInitialization.Id));
    }

    /// <summary>
    /// Verifies that a sword gets the rise of its tier while a staff does not, and that the character class gets
    /// the multiplier wired up. A staff receiving a physical rise on top of its staff rise would scale twice.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateAddsRiseToPhysicalWeaponsOnlyAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        using var context = contextProvider.CreateNewContext();
        var configuration = context.CreateNew<GameConfiguration>();

        var minPhysDamage = context.CreateNew<AttributeDefinition>(Stats.MinimumPhysBaseDmgByWeapon.Id, Stats.MinimumPhysBaseDmgByWeapon.Designation, Stats.MinimumPhysBaseDmgByWeapon.Description);
        configuration.Attributes.Add(minPhysDamage);
        var staffRise = context.CreateNew<AttributeDefinition>(Stats.StaffRise.Id, Stats.StaffRise.Designation, Stats.StaffRise.Description);
        configuration.Attributes.Add(staffRise);
        configuration.Attributes.Add(context.CreateNew<AttributeDefinition>(Stats.PhysicalBaseDmgIncrease.Id, Stats.PhysicalBaseDmgIncrease.Designation, Stats.PhysicalBaseDmgIncrease.Description));
        configuration.Attributes.Add(context.CreateNew<AttributeDefinition>(Stats.HasDoubleWield.Id, Stats.HasDoubleWield.Designation, Stats.HasDoubleWield.Description));

        // A tier 7 axe, a tier 1 sword and a staff.
        var axe = CreateWeapon(context, configuration, group: 2, dropLevel: 147, minPhysDamage);
        var starterSword = CreateWeapon(context, configuration, group: 0, dropLevel: 6, minPhysDamage);
        var staff = CreateWeapon(context, configuration, group: 5, dropLevel: 147, minPhysDamage);
        var staffRisePowerUp = context.CreateNew<ItemBasePowerUpDefinition>();
        staffRisePowerUp.TargetAttribute = staffRise;
        staffRisePowerUp.BaseValue = 65;
        staff.BasePowerUpAttributes.Add(staffRisePowerUp);

        var darkKnight = context.CreateNew<CharacterClass>();
        darkKnight.Number = (byte)CharacterClassNumber.BladeKnight;
        configuration.CharacterClasses.Add(darkKnight);

        await new AddWeaponRiseUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(GetRise(axe)?.BaseValue, Is.EqualTo(25f), "A tier 7 weapon should get the tier 7 rise.");
            Assert.That(GetRise(starterSword)?.BaseValue, Is.EqualTo(8f), "A tier 1 weapon should get the tier 1 rise.");
            Assert.That(GetRise(staff), Is.Null, "A staff must not get a physical rise on top of its staff rise.");

            Assert.That(
                darkKnight.BaseAttributeValues.Any(v => v.Definition?.Id == Stats.PhysicalAttackDamageIncrease.Id && v.Value == 1f),
                Is.True,
                "The multiplier must start neutral, otherwise every physical hit would deal no damage.");
            Assert.That(
                darkKnight.AttributeCombinations.Any(r => r.TargetAttribute?.Id == Stats.PhysicalAttackDamageIncrease.Id
                                                          && r.InputAttribute?.Id == Stats.WeaponRise.Id),
                Is.True,
                "The weapon rise must feed the multiplier.");
            Assert.That(
                darkKnight.AttributeCombinations.Any(r => r.TargetAttribute?.Id == Stats.WeaponRise.Id
                                                          && r.InputAttribute?.Id == Stats.HasDoubleWield.Id),
                Is.True,
                "A double wielding class must average the rise of its two weapons.");
        });
    }

    /// <summary>
    /// Verifies that applying the update twice does not stack a second rise on the same weapon. Updates are
    /// meant to run once, but an interrupted run should not leave a weapon with double the percentage.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask ApplyingTheUpdateTwiceDoesNotStackAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        using var context = contextProvider.CreateNewContext();
        var configuration = context.CreateNew<GameConfiguration>();

        var minPhysDamage = context.CreateNew<AttributeDefinition>(Stats.MinimumPhysBaseDmgByWeapon.Id, Stats.MinimumPhysBaseDmgByWeapon.Designation, Stats.MinimumPhysBaseDmgByWeapon.Description);
        configuration.Attributes.Add(minPhysDamage);
        configuration.Attributes.Add(context.CreateNew<AttributeDefinition>(Stats.PhysicalBaseDmgIncrease.Id, Stats.PhysicalBaseDmgIncrease.Designation, Stats.PhysicalBaseDmgIncrease.Description));
        configuration.Attributes.Add(context.CreateNew<AttributeDefinition>(Stats.HasDoubleWield.Id, Stats.HasDoubleWield.Designation, Stats.HasDoubleWield.Description));

        var sword = CreateWeapon(context, configuration, group: 0, dropLevel: 56, minPhysDamage);

        await new AddWeaponRiseUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await new AddWeaponRiseUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.That(
            sword.BasePowerUpAttributes.Count(pu => pu.TargetAttribute?.Id == Stats.WeaponRise.Id),
            Is.EqualTo(1));
    }

    private static ItemBasePowerUpDefinition? GetRise(ItemDefinition item)
    {
        return item.BasePowerUpAttributes.FirstOrDefault(pu => pu.TargetAttribute?.Id == Stats.WeaponRise.Id);
    }

    private static ItemDefinition CreateWeapon(IContext context, GameConfiguration configuration, int group, byte dropLevel, AttributeDefinition minPhysDamage)
    {
        var item = context.CreateNew<ItemDefinition>();
        item.Group = (byte)group;
        item.DropLevel = dropLevel;
        configuration.Items.Add(item);

        var damage = context.CreateNew<ItemBasePowerUpDefinition>();
        damage.TargetAttribute = minPhysDamage;
        damage.BaseValue = 10;
        item.BasePowerUpAttributes.Add(damage);

        return item;
    }
}
