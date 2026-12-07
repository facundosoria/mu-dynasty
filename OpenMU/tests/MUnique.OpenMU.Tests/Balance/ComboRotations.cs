// <copyright file="ComboRotations.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Balance;

/// <summary>
/// One combo: the three skills, in order, which the knight presses to land a combo hit.
/// </summary>
/// <param name="ClassName">The class which owns the combo.</param>
/// <param name="Name">How the report names it.</param>
/// <param name="Opener">The skill of step one: one of the five basic sword skills.</param>
/// <param name="Middle">The skill of step two.</param>
/// <param name="Finisher">The skill of step three, the one whose hit carries the combo bonus.</param>
/// <remarks>
/// A combo is not a skill and cannot be measured as one: it is a sequence which has to be completed inside
/// <c>SkillComboDefinition.MaximumCompletionTime</c>, and only the hit of its last skill gets
/// <c>Stats.ComboBonus</c> added to it. What the player is really choosing when they combo is a rhythm of three
/// keys, so the contract is written against the whole cycle - its damage and its seconds - and not against any
/// one of the three.
/// </remarks>
public record ComboRotation(string ClassName, string Name, short Opener, short Middle, short Finisher)
{
    /// <summary>
    /// Gets the three skills in the order they are pressed.
    /// </summary>
    public IReadOnlyList<short> Skills => new[] { this.Opener, this.Middle, this.Finisher };
}

/// <summary>
/// The combos the harness measures.
/// </summary>
/// <remarks>
/// The Blade Knight is the only class with a <c>ComboDefinition</c>, and the Blade Master inherits it by walking
/// back through <c>NextGenerationClass</c> (see <c>Player.DetermineComboDefinition</c>). Its steps are defined in
/// <c>SkillsInitializer.CreateSkillCombos</c>: step one is any of the five basic sword skills, step two is
/// Twisting Slash, Rageful Blow, Death Stab or Strike of Destruction, and step three is Twisting Slash, Rageful
/// Blow or Death Stab - but never the same skill as step two, which
/// <c>ComboStateMachine.BuildStates</c> enforces by leaving that transition out.
/// </remarks>
public static class ComboRotations
{
    /// <summary>
    /// Gets every rotation the harness knows.
    /// </summary>
    /// <remarks>
    /// One per finisher, all three opened with Slash because it is the fastest of the five basics and every
    /// player uses the fastest opener they have. The middle step is picked so that the three rotations differ
    /// only in what they end with, which is the choice the kit is actually about.
    /// </remarks>
    public static IReadOnlyList<ComboRotation> All { get; } = new List<ComboRotation>
    {
        new("Blade Master", "combo -> Death Stab", BalanceSkills.Slash, BalanceSkills.TwistingSlash, BalanceSkills.DeathStab),
        new("Blade Master", "combo -> Rageful Blow", BalanceSkills.Slash, BalanceSkills.DeathStab, BalanceSkills.RagefulBlow),
        new("Blade Master", "combo -> Twisting Slash", BalanceSkills.Slash, BalanceSkills.DeathStab, BalanceSkills.TwistingSlash),
    };

    /// <summary>
    /// Gets the rotations of one class.
    /// </summary>
    /// <param name="className">The name of the class.</param>
    /// <returns>Its rotations, empty when the class has no combo.</returns>
    public static IReadOnlyList<ComboRotation> For(string className)
    {
        return All.Where(r => r.ClassName == className).ToList();
    }
}
