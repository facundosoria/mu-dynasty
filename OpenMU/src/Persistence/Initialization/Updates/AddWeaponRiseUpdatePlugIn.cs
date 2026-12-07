// <copyright file="AddWeaponRiseUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Attributes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.CharacterClasses;
using MUnique.OpenMU.Persistence.Initialization.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Gives physical weapons a rise percentage, the counterpart of a staff's magic power.
/// </summary>
/// <remarks>
/// Until now only wizardry weapons contributed a percentage - which multiplies base and skill damage alike -
/// while swords, axes, bows, scepters and gloves contributed flat damage only, and the flat refinement bonus was
/// identical for every weapon in the game. The result was that a weapon was worth roughly four times more to a
/// wizard than to anybody else, and that upgrading from the weakest weapon to the strongest changed the final
/// damage by less than twenty percent.
/// <para>
/// This update adds <see cref="Stats.WeaponRise"/> to every physical weapon, feeding
/// <see cref="Stats.PhysicalAttackDamageIncrease"/>, with a per-tier value and a back-loaded refinement curve.
/// The flat damage tables are deliberately left untouched: a percentage keeps its worth as stats grow, a flat
/// bonus does not, and leaving them alone also keeps the client's item tooltips correct.
/// </para>
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("6a1de6bf-14f0-4c8a-9a1b-4f2ba1d0e5c7")]
public class AddWeaponRiseUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Add weapon rise to physical weapons";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Gives swords, axes, maces, spears, bows, scepters and gloves a rise percentage like a staff has, with a per-tier value and a back-loaded refinement curve, so that the same refinement level is worth the same to every class.";

    /// <summary>
    /// The upper drop level of each tier. Same boundaries for every weapon type, so that weapons of the same
    /// tier are comparable across classes.
    /// </summary>
    private static readonly int[] TierMaximumDropLevel = { 20, 40, 60, 85, 110, 140, int.MaxValue };

    /// <summary>
    /// The rise percentage a physical weapon has at +0, by tier.
    /// </summary>
    private static readonly float[] WeaponRiseByTier = { 8, 10, 12, 14, 17, 19, 25 };

    /// <summary>
    /// The rise bonus per item level, per tier.
    /// </summary>
    private static readonly float[][] WeaponRiseIncreaseByLevel =
    {
        new[] { 0f, 0.1f, 0.3f, 0.5f, 0.8f, 1.1f, 1.5f, 1.9f, 2.5f, 3.2f, 4.0f, 5.1f, 6.3f, 7.9f, 9.7f, 12.0f },
        new[] { 0f, 0.2f, 0.4f, 0.7f, 1.0f, 1.4f, 1.8f, 2.4f, 3.1f, 4.0f, 5.0f, 6.3f, 7.9f, 9.8f, 12.2f, 15.0f },
        new[] { 0f, 0.2f, 0.5f, 0.8f, 1.2f, 1.6f, 2.2f, 2.9f, 3.8f, 4.8f, 6.1f, 7.6f, 9.5f, 11.8f, 14.6f, 18.0f },
        new[] { 0f, 0.2f, 0.5f, 0.9f, 1.4f, 1.9f, 2.6f, 3.4f, 4.4f, 5.6f, 7.1f, 8.9f, 11.1f, 13.7f, 17.0f, 21.0f },
        new[] { 0f, 0.3f, 0.7f, 1.1f, 1.7f, 2.3f, 3.1f, 4.1f, 5.3f, 6.8f, 8.6f, 10.8f, 13.4f, 16.7f, 20.7f, 25.5f },
        new[] { 0f, 0.3f, 0.7f, 1.2f, 1.8f, 2.6f, 3.5f, 4.6f, 5.9f, 7.6f, 9.6f, 12.0f, 15.0f, 18.6f, 23.1f, 28.5f },
        new[] { 0f, 0.4f, 1.0f, 1.6f, 2.4f, 3.4f, 4.6f, 6.0f, 7.8f, 10.0f, 12.6f, 15.8f, 19.8f, 24.5f, 30.4f, 37.5f },
    };

    /// <summary>
    /// The rise percentage a wizardry weapon has at +0, by tier. It replaces the per-item magic power, so that a
    /// staff of a given tier is worth what a physical weapon of that tier is worth.
    /// </summary>
    private static readonly float[] MagicRiseByTier = { 13, 17, 21, 25, 30, 37, 45 };

    /// <summary>
    /// The wizardry rise bonus per item level, per tier.
    /// </summary>
    private static readonly float[][] MagicRiseIncreaseByLevel =
    {
        new[] { 0f, 0.2f, 0.5f, 0.8f, 1.3f, 1.8f, 2.4f, 3.1f, 4.1f, 5.2f, 6.6f, 8.2f, 10.3f, 12.8f, 15.8f, 19.5f },
        new[] { 0f, 0.3f, 0.7f, 1.1f, 1.7f, 2.3f, 3.1f, 4.1f, 5.3f, 6.8f, 8.6f, 10.8f, 13.4f, 16.7f, 20.7f, 25.5f },
        new[] { 0f, 0.4f, 0.8f, 1.4f, 2.0f, 2.9f, 3.9f, 5.1f, 6.6f, 8.4f, 10.6f, 13.3f, 16.6f, 20.6f, 25.5f, 31.5f },
        new[] { 0f, 0.4f, 1.0f, 1.6f, 2.4f, 3.4f, 4.6f, 6.0f, 7.8f, 10.0f, 12.6f, 15.8f, 19.8f, 24.5f, 30.4f, 37.5f },
        new[] { 0f, 0.5f, 1.2f, 2.0f, 2.9f, 4.1f, 5.5f, 7.3f, 9.4f, 12.0f, 15.1f, 19.0f, 23.7f, 29.4f, 36.5f, 45.0f },
        new[] { 0f, 0.7f, 1.4f, 2.4f, 3.6f, 5.0f, 6.8f, 9.0f, 11.6f, 14.8f, 18.7f, 23.4f, 29.2f, 36.3f, 45.0f, 55.5f },
        new[] { 0f, 0.8f, 1.8f, 2.9f, 4.4f, 6.1f, 8.3f, 10.9f, 14.1f, 18.0f, 22.7f, 28.5f, 35.6f, 44.2f, 54.7f, 67.5f },
    };

    /// <summary>
    /// The classes which can wield two weapons at once. Their rise has to be averaged, otherwise a second weapon
    /// would grant its percentage a second time.
    /// </summary>
    private static readonly short[] DoubleWieldClassNumbers =
    {
        (short)CharacterClassNumber.DarkKnight,
        (short)CharacterClassNumber.BladeKnight,
        (short)CharacterClassNumber.BladeMaster,
        (short)CharacterClassNumber.MagicGladiator,
        (short)CharacterClassNumber.DuelMaster,
        (short)CharacterClassNumber.RageFighter,
        (short)CharacterClassNumber.FistMaster,
    };

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 08, 04, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var weaponRise = context.CreateNew<AttributeDefinition>(Stats.WeaponRise.Id, Stats.WeaponRise.Designation, Stats.WeaponRise.Description);
        gameConfiguration.Attributes.Add(weaponRise);

        var physicalAttackDamageIncrease = context.CreateNew<AttributeDefinition>(Stats.PhysicalAttackDamageIncrease.Id, Stats.PhysicalAttackDamageIncrease.Designation, Stats.PhysicalAttackDamageIncrease.Description);
        physicalAttackDamageIncrease.MaximumValue = Stats.PhysicalAttackDamageIncrease.MaximumValue;
        gameConfiguration.Attributes.Add(physicalAttackDamageIncrease);

        this.UpdateCharacterClasses(context, gameConfiguration, weaponRise, physicalAttackDamageIncrease);
        this.AddRiseToPhysicalWeapons(context, gameConfiguration, weaponRise);
        this.MoveMagicWeaponsToTierRise(context, gameConfiguration);

        return ValueTask.CompletedTask;
    }

    private static ItemLevelBonusTable[] CreateTables(IContext context, GameConfiguration gameConfiguration, float[][] valuesByTier, string namePrefix, string descriptionSuffix)
    {
        var tables = new ItemLevelBonusTable[valuesByTier.Length];
        for (int tier = 1; tier <= valuesByTier.Length; tier++)
        {
            var table = context.CreateNew<ItemLevelBonusTable>();
            gameConfiguration.ItemLevelBonusTables.Add(table);
            table.Name = $"{namePrefix} (Tier {tier})";
            table.Description = $"The rise percentage bonus per item level for tier {tier} {descriptionSuffix}.";
            var values = valuesByTier[tier - 1];
            for (int level = 0; level < values.Length; level++)
            {
                if (values[level] == 0)
                {
                    continue;
                }

                var levelBonus = context.CreateNew<LevelBonus>();
                levelBonus.Level = level;
                levelBonus.AdditionalValue = values[level];
                table.BonusPerLevel.Add(levelBonus);
            }

            tables[tier - 1] = table;
        }

        return tables;
    }

    private static int GetTier(int dropLevel)
    {
        for (int tier = 0; tier < TierMaximumDropLevel.Length; tier++)
        {
            if (dropLevel <= TierMaximumDropLevel[tier])
            {
                return tier + 1;
            }
        }

        return TierMaximumDropLevel.Length;
    }

    /// <summary>
    /// Decides whether an item takes part in the physical damage channel. Staves, sticks and books don't - they
    /// already have their own rise - with the deliberate exception of the magic gladiator's "magic swords",
    /// which are swords carrying a staff rise and so belong to both channels.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns><c>true</c> if the item should get a weapon rise.</returns>
    private static bool IsPhysicalWeapon(ItemDefinition item)
    {
        if (item.IsAmmunition
            || !item.BasePowerUpAttributes.Any(pu => pu.TargetAttribute?.Id == Stats.MinimumPhysBaseDmgByWeapon.Id))
        {
            return false;
        }

        var isWizardryWeapon = item.BasePowerUpAttributes.Any(pu => pu.TargetAttribute?.Id == Stats.StaffRise.Id
                                                                    || pu.TargetAttribute?.Id == Stats.BookRise.Id);
        return !isWizardryWeapon || item.Group == (int)ItemGroups.Swords;
    }

    private void UpdateCharacterClasses(IContext context, GameConfiguration gameConfiguration, AttributeDefinition weaponRise, AttributeDefinition physicalAttackDamageIncrease)
    {
        var physicalBaseDmgIncrease = Stats.PhysicalBaseDmgIncrease.GetPersistent(gameConfiguration);
        var hasDoubleWield = Stats.HasDoubleWield.GetPersistent(gameConfiguration);

        foreach (var characterClass in gameConfiguration.CharacterClasses)
        {
            characterClass.BaseAttributeValues.Add(context.CreateNew<ConstValueAttribute>(1f, physicalAttackDamageIncrease));

            characterClass.AttributeCombinations.Add(context.CreateNew<AttributeRelationship>(
                physicalAttackDamageIncrease,
                1.0f / 100,
                weaponRise,
                InputOperator.Multiply,
                default(AttributeDefinition?),
                AggregateType.AddRaw));

            if (DoubleWieldClassNumbers.Contains(characterClass.Number))
            {
                characterClass.AttributeCombinations.Add(context.CreateNew<AttributeRelationship>(
                    weaponRise,
                    0.5f,
                    hasDoubleWield,
                    InputOperator.ExponentiateByAttribute,
                    default(AttributeDefinition?),
                    AggregateType.Multiplicate));
            }

            // The elf's ammunition bonus moves to the new multiplier, so that it covers the skill damage as well.
            // On PhysicalBaseDmgIncrease it only multiplied the base damage, and in PVE the elf attacks with a
            // skill - so most of the arrow bonus was being thrown away.
            var ammunitionRelationship = characterClass.AttributeCombinations
                .FirstOrDefault(r => r.TargetAttribute?.Id == physicalBaseDmgIncrease.Id
                                     && r.InputOperator == InputOperator.Add
                                     && r.InputAttribute?.Designation == "Ammunition Damage Increase");
            if (ammunitionRelationship is not null)
            {
                ammunitionRelationship.TargetAttribute = physicalAttackDamageIncrease;
            }
        }
    }

    /// <summary>
    /// Moves the wizardry weapons from their per-item magic power to the per-tier rise. Their magic power values
    /// are lumpy - a tier 4 staff can carry almost as much as a tier 7 one - which is why upgrading a staff was
    /// barely felt, and why a staff could not be matched against a physical weapon of the same tier.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    private void MoveMagicWeaponsToTierRise(IContext context, GameConfiguration gameConfiguration)
    {
        var tables = CreateTables(context, gameConfiguration, MagicRiseIncreaseByLevel, "Magic Rise", "magic weapons");

        foreach (var item in gameConfiguration.Items)
        {
            var rise = item.BasePowerUpAttributes.FirstOrDefault(pu => pu.TargetAttribute?.Id == Stats.StaffRise.Id
                                                                       || pu.TargetAttribute?.Id == Stats.BookRise.Id);
            if (rise is null)
            {
                continue;
            }

            var tier = GetTier(item.DropLevel);
            rise.BaseValue = MagicRiseByTier[tier - 1];
            rise.BonusPerLevelTable = tables[tier - 1];
        }
    }

    private void AddRiseToPhysicalWeapons(IContext context, GameConfiguration gameConfiguration, AttributeDefinition weaponRise)
    {
        var tables = CreateTables(context, gameConfiguration, WeaponRiseIncreaseByLevel, "Weapon Rise", "physical weapons");

        foreach (var item in gameConfiguration.Items.Where(IsPhysicalWeapon))
        {
            if (item.BasePowerUpAttributes.Any(pu => pu.TargetAttribute?.Id == weaponRise.Id))
            {
                continue;
            }

            var tier = GetTier(item.DropLevel);
            var powerUp = context.CreateNew<ItemBasePowerUpDefinition>();
            powerUp.TargetAttribute = weaponRise;
            powerUp.BaseValue = WeaponRiseByTier[tier - 1];
            powerUp.AggregateType = AggregateType.AddRaw;
            powerUp.BonusPerLevelTable = tables[tier - 1];
            item.BasePowerUpAttributes.Add(powerUp);
        }
    }
}
