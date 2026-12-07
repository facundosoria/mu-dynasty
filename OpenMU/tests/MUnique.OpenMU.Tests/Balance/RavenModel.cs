// <copyright file="RavenModel.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Balance;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Pet;

/// <summary>
/// What the dark raven adds to the dark lord, in the same currency as everything else: damage per second.
/// </summary>
/// <remarks>
/// <para>
/// The raven is to the dark lord what the combo is to the knight - the thing the class is contracted with, not a
/// bonus on top of it. It is also the only route by which <see cref="Stats.TotalLeadership"/> buys damage at all:
/// it feeds the raven's damage at <c>Leadership / 8</c> and <c>/ 4</c> and its attack speed at <c>/ 50</c>, while
/// every scepter skill scales off strength and energy alone.
/// </para>
/// <para>
/// The harness cannot run <c>RavenCommandManager</c> itself - it is a wall clock loop of <c>Task.Delay</c> which
/// would make a measurement take as long as the fight. What it does instead is what the model does everywhere
/// else: take the rate from the code and the damage from the real calculation. The damage is not modelled at
/// all - it comes from <see cref="AttackableExtensions.CalculateDamageAsync"/> through the very
/// <see cref="AttackerSurrogate"/> the pet attacks with, so misses, criticals and the monster's defense are the
/// game's own.
/// </para>
/// </remarks>
public static class RavenModel
{
    /// <summary>
    /// The name of the pet in the item configuration.
    /// </summary>
    public const string PetName = "Dark Raven";

    /// <summary>
    /// The level the roster equips the raven at.
    /// </summary>
    /// <remarks>
    /// ⚠️ This is an assumption, and a load-bearing one: the raven gains fifteen points of minimum and maximum
    /// damage per level, so its share of the class moves a long way between a fresh raven and this one. 50 is
    /// <c>darkRaven.MaximumItemLevel</c>, so what the report measures is the <b>ceiling</b> of the raven's
    /// contribution. A dark lord earlier in the pet's life gets less of it, and the skills - which are tuned
    /// against this number - do not grow to cover the gap.
    /// </remarks>
    public const byte MeasuredLevel = 50;

    /// <summary>
    /// The chance of a cycle being a range attack instead of a single hit, from <c>RavenCommandManager</c>.
    /// </summary>
    private const double RangeAttackChance = 0.3;

    /// <summary>
    /// How many hits one range attack lands, from <c>RavenCommandManager.RangeAttackAsync</c>.
    /// </summary>
    /// <remarks>
    /// It is three hits <b>in total</b> and not three per target: the loop walks <c>_targetBuffer[i % Count]</c>,
    /// so a lone monster takes all three and a group of three takes one each. The raven therefore deals the same
    /// damage per second whether it faces one target or five - it spreads that damage, it does not multiply it.
    /// </remarks>
    private const int RangeAttackHits = 3;

    /// <summary>
    /// Gets the hits one attack cycle of the raven is worth on average: 0.7 * 1 + 0.3 * 3.
    /// </summary>
    public static double ExpectedHitsPerCycle => ((1 - RangeAttackChance) * 1) + (RangeAttackChance * RangeAttackHits);

    /// <summary>
    /// Gets how long one attack cycle of the raven takes, as <c>RavenCommandManager.AttackDelay</c> computes it.
    /// </summary>
    /// <param name="ravenAttributes">The raven's attribute system.</param>
    /// <returns>The cycle time.</returns>
    public static TimeSpan CycleTime(IAttributeSystem ravenAttributes)
    {
        return TimeSpan.FromMilliseconds(Math.Max(100, 1500 - (ravenAttributes[Stats.AttackSpeed] * 10)));
    }

    /// <summary>
    /// Measures what the raven of a character does to the reference monster.
    /// </summary>
    /// <param name="owner">The dark lord the raven belongs to.</param>
    /// <param name="target">The monster to measure against.</param>
    /// <param name="iterations">How many attacks to average over.</param>
    /// <returns>The measurement, or <c>null</c> when the character has no raven equipped.</returns>
    public static async ValueTask<RavenMeasurement?> MeasureAsync(Player owner, IAttackable target, int iterations)
    {
        if (owner.Attributes![Stats.RavenMaximumDamage] <= 0)
        {
            return null;
        }

        var ravenAttributes = new RavenAttributeSystem(owner);
        var surrogate = new AttackerSurrogate(owner, ravenAttributes);

        var hits = 0L;
        var totalDamage = 0UL;
        for (var i = 0; i < iterations; i++)
        {
            var hit = await surrogate.CalculateDamageAsync(target, null, false).ConfigureAwait(false);
            var damage = hit.HealthDamage + hit.ShieldDamage;
            if (damage > 0)
            {
                hits++;
                totalDamage += damage;
            }
        }

        // Averaged over every attempt and not only the ones which landed, so the miss rate is already inside it -
        // the same convention the skill measurement uses.
        var damagePerAttack = (double)totalDamage / iterations;
        var cycle = CycleTime(ravenAttributes);
        var damagePerSecond = damagePerAttack * ExpectedHitsPerCycle / cycle.TotalSeconds;

        return new RavenMeasurement(
            owner.Attributes[Stats.RavenLevel],
            owner.Attributes[Stats.TotalLeadership],
            ravenAttributes[Stats.AttackSpeed],
            cycle,
            (double)hits / iterations,
            damagePerAttack,
            damagePerSecond);
    }
}

/// <summary>
/// What one character's raven is worth.
/// </summary>
/// <param name="Level">The level of the equipped raven.</param>
/// <param name="Leadership">The owner's leadership, which is what drives the two numbers below.</param>
/// <param name="AttackSpeed">The raven's attack speed.</param>
/// <param name="Cycle">How long one attack cycle takes.</param>
/// <param name="HitRate">The share of attacks which land.</param>
/// <param name="DamagePerAttack">The average damage of one attack, misses included.</param>
/// <param name="DamagePerSecond">The damage per second the raven adds to its owner.</param>
public record RavenMeasurement(
    float Level,
    float Leadership,
    float AttackSpeed,
    TimeSpan Cycle,
    double HitRate,
    double DamagePerAttack,
    double DamagePerSecond)
{
    /// <summary>
    /// Gets how many seconds the raven alone would need to kill a monster of the given health.
    /// </summary>
    /// <param name="monsterHealth">The health of the monster.</param>
    /// <returns>The seconds, or infinity when the raven does no damage.</returns>
    public double SecondsToKill(float monsterHealth) =>
        this.DamagePerSecond > 0 ? monsterHealth / this.DamagePerSecond : double.PositiveInfinity;
}
