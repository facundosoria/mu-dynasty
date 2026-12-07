// <copyright file="BalanceBuild.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Balance;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// One character of the balance test roster: a class, a way of spending its stat points, and the weapon it holds.
/// </summary>
/// <param name="ClassName">The name of the character class, as it is called in the configuration.</param>
/// <param name="ArchetypeName">The name of the archetype, used in the report.</param>
/// <param name="WeaponName">The name of the weapon to equip.</param>
/// <param name="Allocation">How the free stat points are split. The shares are normalized, so they don't have
/// to add up to exactly one.</param>
/// <param name="AmmunitionName">The ammunition to equip, for weapons which need it. Arrows and bolts carry a
/// damage percentage of their own, so a bow measured without them reads low.</param>
/// <param name="PetName">The pet to equip, for the classes whose damage includes one. Only the dark lord has
/// one which attacks: his raven is contracted as part of the class and not as a bonus on top of it.</param>
/// <param name="PetLevel">The level to equip <paramref name="PetName"/> at. It is the pet what feeds
/// <c>Stats.RavenLevel</c>, and the raven gains fifteen points of damage per level.</param>
/// <param name="OffHandName">The item to put in the left hand. Only the summoner has one which changes the
/// measurement: her books are the last items in the game which still grant a skill on equip, and they are what
/// turns <see cref="Stats.BookRise"/> into curse damage. A summoner measured without one does not have her
/// curse skills at all in the real game, and the damage the harness would still roll for them comes out at the
/// bare <see cref="Stats.CurseAttackDamageIncrease"/> of 1.</param>
public record BalanceBuild(
    string ClassName,
    string ArchetypeName,
    string WeaponName,
    IReadOnlyDictionary<AttributeDefinition, float> Allocation,
    string? AmmunitionName = null,
    string? PetName = null,
    byte PetLevel = 0,
    string? OffHandName = null)
{
    /// <summary>
    /// Gets the character level every test character is created at.
    /// </summary>
    public int Level => BalanceRules.Level;

    /// <summary>
    /// Gets the reset count every test character is created at.
    /// </summary>
    public int Resets => BalanceRules.Resets;

    /// <summary>
    /// Gets the name the character and its account get.
    /// </summary>
    public string Name => $"{this.ClassName}-{this.ArchetypeName}";

    /// <summary>
    /// Gets the amount of stat points this build puts into the given attribute, floor included.
    /// </summary>
    /// <param name="attribute">The base stat attribute.</param>
    /// <returns>The number of points.</returns>
    public float PointsIn(AttributeDefinition attribute)
    {
        var floor = BalanceRules.SurvivalFloor.GetValueOrDefault(attribute, 0);
        var freeBudget = BalanceRules.StatPointBudget - BalanceRules.SurvivalFloor.Values.Sum();
        var totalShare = this.Allocation.Values.Sum();
        var share = totalShare > 0 ? this.Allocation.GetValueOrDefault(attribute, 0) / totalShare : 0;
        return floor + (freeBudget * share);
    }
}

/// <summary>
/// The rules of the measurement which are the same for every character. These come from <c>00-reglas.md</c>,
/// which is the document the balance plan makes the reference for the whole test.
/// </summary>
/// <remarks>
/// ⚠️ <c>00-reglas.md</c>, <c>01-builds.md</c> and <c>02-matriz-skills.md</c> were lost before they were ever
/// committed. The numbers below are the ones quoted inside <c>03-refinamiento.md</c> and <c>PLAN.md</c>, which
/// survived; the archetypes in <see cref="BalanceBuilds"/> had to be reconstructed from the scaling routes in the
/// class initializers. Both are provisional until WP1 and WP2 are redone - this is the one place to change them.
/// </remarks>
public static class BalanceRules
{
    /// <summary>
    /// The character level of every test character.
    /// </summary>
    public const int Level = 400;

    /// <summary>
    /// The reset count of every test character.
    /// </summary>
    public const int Resets = 15;

    /// <summary>
    /// The stat point budget every class gets, identical for all of them: 4500 from the resets plus 390 levels
    /// times the six points a level grants.
    /// </summary>
    public const float StatPointBudget = 6840;

    /// <summary>
    /// The monster the damage is measured against: level 80, 17000 health, 215 defense, 150 defense rate.
    /// </summary>
    public const string ReferenceMonster = "Iron Wheel";

    /// <summary>
    /// The refinement levels the sweep covers.
    /// </summary>
    public static readonly byte[] RefinementLevels = { 6, 9, 11, 13 };

    /// <summary>
    /// The points every build spends before the archetype gets the rest. Vitality and agility are the survival
    /// floor: without one, the test characters are pure damage dummies which could not survive the monster they
    /// are killing, and the damage they show is one no real character reaches. The strength floor is not a design
    /// choice but a fact of the equipment - a T5 weapon asks for up to 180 strength, so a build which puts nothing
    /// there could not hold the weapon it is being measured with.
    /// </summary>
    public static readonly IReadOnlyDictionary<AttributeDefinition, float> SurvivalFloor =
        new Dictionary<AttributeDefinition, float>
        {
            { Stats.BaseVitality, 700 },
            { Stats.BaseAgility, 400 },
            { Stats.BaseStrength, 200 },
        };
}
