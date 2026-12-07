// <copyright file="PartyBuffs.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Balance;


/// <summary>
/// One buff of the party scenario: which class casts it, with which build, and which skill.
/// </summary>
/// <param name="ClassName">The name of the casting character class, as the configuration calls it.</param>
/// <param name="ArchetypeName">The archetype of <see cref="BalanceBuilds"/> the caster is built with. It decides
/// how strong the buff is, because every one of them scales with the caster's own stats.</param>
/// <param name="Skill">The buff skill.</param>
/// <param name="Effect">What the buff does to the character which receives it, for the report.</param>
/// <param name="SelfCast">Whether the skill can only be cast on oneself. Such a buff is applied only when the
/// measured character is of the casting class, and it is the character itself which casts it.</param>
public record PartyBuff(
    string ClassName,
    string ArchetypeName,
    short Skill,
    string Effect,
    bool SelfCast = false);

/// <summary>
/// The buffs a full party keeps on one of its members, which is the scenario the balance contract is measured
/// in - see <c>docs/pve-balance/09-buffs-de-party.md</c>.
/// </summary>
/// <remarks>
/// <para>
/// Every caster is a level <see cref="BalanceRules.Level"/> character with <see cref="BalanceRules.Resets"/>
/// resets and the same <see cref="BalanceRules.StatPointBudget"/> as the character being measured, so the
/// magnitudes below are the ones a real party of maxed characters produces - nothing here is hand-entered.
/// The archetype of each caster is the one which makes its buff strongest, because a party takes the best
/// buffer it can find and balance has to hold in that case.
/// </para>
/// <para>
/// Deliberately out of the roster:
/// <list type="bullet">
/// <item>the regenerations (Heal, Recovery): they refill health and shield, they do not change a hit;</item>
/// <item>the target debuffs (Innovation, Weakness, Killing Blow): they are cast on the monster, they roll a
/// chance and they last seconds - they are not something a party keeps up;</item>
/// <item>the self-only buffs of the other classes (Berserker, Defense): nobody can give them away;</item>
/// <item>the master tree strengtheners, wings, pets, excellent and ancient items, which the whole balance
/// work leaves out of scope.</item>
/// </list>
/// </para>
/// </remarks>
public static class PartyBuffs
{
    /// <summary>
    /// Gets the roster.
    /// </summary>
    public static IReadOnlyList<PartyBuff> All { get; } = new List<PartyBuff>
    {
        // The elf's own two buffs. Their caster is another elf of the archery build: once they scale with the
        // four stats, every elf buffs the same, so the archetype stops mattering.
        new("High Elf", "arqueria", BalanceSkills.GreaterDamage, "Greater Damage Bonus: flat damage added to every hit"),
        new("High Elf", "arqueria", BalanceSkills.GreaterDefense, "Defense Final: armour"),

        // Only an elf can carry it, and only for herself.
        new("High Elf", "arqueria", BalanceSkills.InfinityArrow, "no ammunition is spent", SelfCast: true),

        // Health and shield. They change nothing about the damage dealt, and they are in the roster because the
        // scenario has to be the whole party, not the part of it which happens to matter today.
        new("Blade Master", "energia", BalanceSkills.SwellLife, "Swell Life Health Increase: maximum health"),
        new("Grand Master", "energia", BalanceSkills.SoulBarrier, "Soul Barrier Receive Decrement: damage taken"),
        new("Fist Master", "energia", BalanceSkills.IncreaseHealth, "Total Vitality"),
        new("Fist Master", "energia", BalanceSkills.IncreaseBlock, "Defense Rate: chance of being hit"),
        new("Dimension Master", "libro", BalanceSkills.DamageReflection, "reflects a share of the damage taken"),

        // The two which move the clock: the lord's critical damage, and the gladiator's speed.
        new("Lord Emperor", "comando", BalanceSkills.IncreaseCriticalDamage, "Critical Damage Bonus: damage added to every critical hit"),
        new("Duel Master", "hibrida", BalanceSkills.BladeRhythm, "Attack Speed Increase: attack and magic speed, multiplicative"),

        // Wizardry damage only, so it does nothing for a physical class - but it belongs to the scenario for the
        // classes which do cast.
        new("Grand Master", "energia", BalanceSkills.ExpansionOfWizardry, "Maximum Wizardry Base Damage"),
    };
}
