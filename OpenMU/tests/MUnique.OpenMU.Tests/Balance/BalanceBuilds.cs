// <copyright file="BalanceBuilds.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Balance;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The roster the sweep measures: one entry per class and archetype.
/// </summary>
/// <remarks>
/// <para>
/// ⚠️ <b>Provisional.</b> This table stands in for <c>01-builds.md</c>, which was lost. Each archetype below is
/// backed by a scaling route which actually exists in the class initializers - none of them is invented - but
/// which of them are officially viable, and how much damage each is supposed to do relative to the others, is a
/// design decision that belongs to WP1. Until that document is redone, read the results as "what the code does",
/// not as "what is off target".
/// </para>
/// <para>
/// The weapons are the best common T5 weapon of each class, which is the condition <c>03-refinamiento.md</c>
/// declares for the class comparison. Armour is deliberately absent: it does not change the damage dealt.
/// </para>
/// </remarks>
public static class BalanceBuilds
{
    /// <summary>
    /// Gets the roster.
    /// </summary>
    public static IReadOnlyList<BalanceBuild> All { get; } = new List<BalanceBuild>
    {
        // MinimumPhysBaseDmg = Str/6, and SkillMultiplier gains 0.001 per point of energy - so energy is a real
        // second route for the knight, not a dump stat. Agility buys attack speed at Agi/15 and attack rate.
        new("Blade Master", "fuerza", "Dark Breaker", Split((Stats.BaseStrength, 1))),
        new("Blade Master", "energia", "Dark Breaker", Split((Stats.BaseStrength, 0.6f), (Stats.BaseEnergy, 0.4f))),
        new("Blade Master", "fuerza-agi", "Dark Breaker", Split((Stats.BaseStrength, 0.6f), (Stats.BaseAgility, 0.4f))),

        // MinWizBaseDmg = Ene/9. Agility gives the wizard magic speed at Agi/10, the second best ratio in the
        // game, so trading energy for agility is a real decision and not a waste.
        new("Grand Master", "energia", "Platina Staff", Split((Stats.BaseEnergy, 1))),
        new("Grand Master", "energia-agi", "Platina Staff", Split((Stats.BaseEnergy, 0.5f), (Stats.BaseAgility, 0.5f))),
        new("Grand Master", "mixta", "Platina Staff", Split((Stats.BaseEnergy, 0.5f), (Stats.BaseAgility, 0.3f), (Stats.BaseVitality, 0.2f))),

        // ArcheryMin = Agi/7 + Str/14. The elf is measured with a bow only - the melee route exists in the code
        // but is not a build this server supports.
        new("High Elf", "arqueria", "Albatross Bow", Split((Stats.BaseAgility, 0.7f), (Stats.BaseStrength, 0.3f)), AmmunitionName: "Arrows"),
        new("High Elf", "arqueria-agi", "Albatross Bow", Split((Stats.BaseAgility, 1)), AmmunitionName: "Arrows"),

        // MinPhys = Str/6 + Ene/12 and MinWiz = Ene/9: energy feeds both damage types at once. Each build is
        // measured against every skill of the class, so the physical builds are judged on their physical skills
        // and the magic ones on their magic skills.
        new("Duel Master", "fuerza", "Rune Blade", Split((Stats.BaseStrength, 1))),
        new("Duel Master", "energia", "Rune Blade", Split((Stats.BaseEnergy, 1))),
        new("Duel Master", "hibrida", "Rune Blade", Split((Stats.BaseStrength, 0.5f), (Stats.BaseEnergy, 0.5f))),
        new("Duel Master", "fuerza-agi", "Rune Blade", Split((Stats.BaseStrength, 0.6f), (Stats.BaseAgility, 0.4f))),
        new("Duel Master", "energia-agi", "Rune Blade", Split((Stats.BaseEnergy, 0.6f), (Stats.BaseAgility, 0.4f))),

        // MinPhys = Str/7 + Ene/14; leadership feeds the raven, the scepter bonus and the attack rate. Agility
        // is worth more here than anywhere except the rage fighter: Agi/10 for both speeds.
        //
        // Every one of them buys energy, which is not optional for this class: his own kit locks four skills
        // behind it. Chaotic Diseier asks for 16 and the class base is 15, so a dark lord who spends nothing on
        // energy cannot cast it, nor Fire Burst (79), Fire Scream (70) or Electric Spike (126). A tenth of the
        // budget clears every gate with room to spare, and energy is no dump stat here either - MinPhys takes
        // Ene/14 and SkillMultiplier gains 0.0005 per point. The raven rides along on all three, because the
        // class is contracted together with it.
        new("Lord Emperor", "fuerza", "Shining Scepter", Split((Stats.BaseStrength, 0.65f), (Stats.BaseLeadership, 0.25f), (Stats.BaseEnergy, 0.1f)), PetName: RavenModel.PetName, PetLevel: RavenModel.MeasuredLevel),
        new("Lord Emperor", "comando", "Shining Scepter", Split((Stats.BaseStrength, 0.35f), (Stats.BaseLeadership, 0.55f), (Stats.BaseEnergy, 0.1f)), PetName: RavenModel.PetName, PetLevel: RavenModel.MeasuredLevel),
        new("Lord Emperor", "fuerza-agi", "Shining Scepter", Split((Stats.BaseStrength, 0.5f), (Stats.BaseAgility, 0.3f), (Stats.BaseLeadership, 0.1f), (Stats.BaseEnergy, 0.1f)), PetName: RavenModel.PetName, PetLevel: RavenModel.MeasuredLevel),

        // MinPhys = (Str+Agi)/7, wizardry and curse both from Ene/9 - the two damage types come out of the same
        // stat and differ only in which hand pays for them: the stick raises the wizardry half through
        // Stats.StaffRise, the book raises the curse half through Stats.BookRise, and the book is also what
        // grants the curse skill in the first place. That is why she is the one class measured with something
        // in the left hand, and why the book she carries is an archetype and not a detail: the three of them are
        // three different skills at two different item tiers. "sin-libro" is the summoner who keeps her shield -
        // she has the stick half of the kit and nothing else.
        new("Dimension Master", "libro", "Storm Blitz Stick", Split((Stats.BaseEnergy, 1)), OffHandName: "Book of Lagle"),
        new("Dimension Master", "libro-neil", "Storm Blitz Stick", Split((Stats.BaseEnergy, 1)), OffHandName: "Book of Neil"),
        new("Dimension Master", "libro-samut", "Storm Blitz Stick", Split((Stats.BaseEnergy, 1)), OffHandName: "Book of Sahamutt"),
        new("Dimension Master", "sin-libro", "Storm Blitz Stick", Split((Stats.BaseEnergy, 1))),
        new("Dimension Master", "libro-agi", "Storm Blitz Stick", Split((Stats.BaseEnergy, 0.6f), (Stats.BaseAgility, 0.4f)), OffHandName: "Book of Lagle"),

        // MinPhys = Str/7 + Vit/15, SkillMultiplier gains 0.001 per energy point and VitalitySkillMultiplier
        // gains 0.001 per vitality point. Agility is worth the most of any class here: Agi/9 for both speeds.
        new("Fist Master", "fuerza", "Piercing Blade Glove", Split((Stats.BaseStrength, 1))),
        new("Fist Master", "vitalidad", "Piercing Blade Glove", Split((Stats.BaseVitality, 1))),
        new("Fist Master", "energia", "Piercing Blade Glove", Split((Stats.BaseStrength, 0.6f), (Stats.BaseEnergy, 0.4f))),
        new("Fist Master", "fuerza-agi", "Piercing Blade Glove", Split((Stats.BaseStrength, 0.4f), (Stats.BaseAgility, 0.6f))),
    };

    private static IReadOnlyDictionary<AttributeDefinition, float> Split(params (AttributeDefinition Attribute, float Share)[] shares)
    {
        return shares.ToDictionary(s => s.Attribute, s => s.Share);
    }
}
