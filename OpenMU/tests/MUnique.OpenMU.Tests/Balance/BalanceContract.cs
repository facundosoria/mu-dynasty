// <copyright file="BalanceContract.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Balance;

/// <summary>
/// What one skill of a class promises: how many seconds it takes to kill the reference monster, and at which
/// distance that promise is measured.
/// </summary>
/// <param name="Skill">The skill.</param>
/// <param name="Role">What the skill is for, in the kit: single target, spot, control.</param>
/// <param name="TargetSeconds">How many seconds one use after another may take to kill
/// <see cref="BalanceRules.ReferenceMonster"/>, with the whole party's buffs up.</param>
/// <param name="ReferenceDistance">The distance in tiles the promise is measured at. It matters for the skills
/// whose hit count falls with distance - Triple Shot lands its three arrows point blank and one from afar, and
/// its contract is the point blank one, because the kit rewards closing in.</param>
public record SkillContract(short Skill, string Role, int TargetSeconds, int ReferenceDistance);

/// <summary>
/// What one combo of a class promises. Same currency as <see cref="SkillContract"/> - seconds to kill the
/// reference monster - but the thing being timed is a whole three key cycle instead of one key.
/// </summary>
/// <param name="Rotation">The name of the rotation, as <see cref="ComboRotations"/> spells it.</param>
/// <param name="Role">What the combo is for, in the kit.</param>
/// <param name="TargetSeconds">How many seconds cycle after cycle may take to kill the reference monster.</param>
/// <param name="ReferenceDistance">The distance the promise is measured at.</param>
public record ComboContract(string Rotation, string Role, int TargetSeconds, int ReferenceDistance);

/// <summary>
/// The seconds each class owes, from <c>docs/pve-balance/02-kits-por-clase.md</c>.
/// </summary>
/// <remarks>
/// The contract is in seconds and not in damage on purpose: a skill which hits for half at twice the rate is
/// worth the same, and only the clock says so. The reference is 30 seconds for the single target skill of every
/// class; the area skills buy their targets by being slower per target.
/// </remarks>
public static class BalanceContract
{
    /// <summary>
    /// The tolerance the plan allows around each target: ten percent either way.
    /// </summary>
    public const double Tolerance = 0.10;

    private static readonly IReadOnlyList<SkillContract> HighElf = new List<SkillContract>
    {
        new(BalanceSkills.TripleShot, "un objetivo (referencia)", 30, 1),
        new(BalanceSkills.IceArrow, "un objetivo + control", 40, 3),
        new(BalanceSkills.Penetration, "un objetivo, a distancia", 40, 3),
        new(BalanceSkills.MultiShot, "spot (la única de área)", 50, 3),
    };

    /// <summary>
    /// The knight's kit. The reference of the class is not a skill but the combo, so every skill below is
    /// contracted slower than the 30 seconds the combo owes - which is what makes comboing the right thing to
    /// do and spamming one key the fallback.
    /// </summary>
    private static readonly IReadOnlyList<SkillContract> BladeMaster = new List<SkillContract>
    {
        new(BalanceSkills.FallingSlash, "combustible del combo", 90, 1),
        new(BalanceSkills.Lunge, "combustible del combo", 90, 1),
        new(BalanceSkills.Uppercut, "combustible del combo", 90, 1),
        new(BalanceSkills.Cyclone, "combustible del combo", 90, 1),
        new(BalanceSkills.Slash, "combustible del combo", 90, 1),
        new(BalanceSkills.TwistingSlash, "spot (la única de área)", 50, 1),
        new(BalanceSkills.RagefulBlow, "un objetivo (wind strike)", 35, 3),
        new(BalanceSkills.DeathStab, "un objetivo, final de combo", 45, 1),
        new(BalanceSkills.CrescentMoonSlash, "un objetivo, secundaria", 60, 3),
        new(BalanceSkills.Impale, "un objetivo, secundaria", 60, 3),
        new(BalanceSkills.FireBreath, "un objetivo, secundaria", 60, 3),
        new(BalanceSkills.StrikeOfDestruction, "un objetivo, a distancia", 60, 5),
    };

    /// <summary>
    /// The three combos of the knight, all of them contracted at the base of 30 seconds: which finisher the
    /// player picks is a choice about what the last hit does - spread it or not - and not about how fast the
    /// combo kills one monster.
    /// </summary>
    private static readonly IReadOnlyList<ComboContract> BladeMasterCombos = new List<ComboContract>
    {
        new("combo -> Death Stab", "un objetivo (referencia)", 30, 1),
        new("combo -> Rageful Blow", "un objetivo (referencia)", 30, 1),
        new("combo -> Twisting Slash", "un objetivo, reparte en el final", 30, 1),
    };

    /// <summary>
    /// The wizard's kit: one single target skill and three area ones, which is the opposite shape of the other
    /// two classes. The three areas are not interchangeable - each one costs more seconds than the last, and buys
    /// either a wider spread or more range with them - so which one is right depends on the shape of the group,
    /// not on which is strongest.
    /// </summary>
    private static readonly IReadOnlyList<SkillContract> GrandMaster = new List<SkillContract>
    {
        new(BalanceSkills.Cometfall, "un objetivo (referencia)", 30, 1),
        new(BalanceSkills.Decay, "área chica y cercana", 45, 3),
        new(BalanceSkills.IceStorm, "área ancha + control de hielo", 55, 3),
        new(BalanceSkills.EvilSpirit, "área de alcance largo", 60, 3),
        new(BalanceSkills.Poison, "un objetivo, secundaria", 60, 3),
        new(BalanceSkills.Meteorite, "un objetivo, secundaria", 60, 3),
        new(BalanceSkills.Lightning, "un objetivo, secundaria", 60, 3),
        new(BalanceSkills.FireBall, "un objetivo, secundaria", 60, 3),
        new(BalanceSkills.Flame, "área, secundaria", 60, 3),
        new(BalanceSkills.Ice, "un objetivo, secundaria", 60, 3),
        new(BalanceSkills.Twister, "área, secundaria", 60, 3),
        new(BalanceSkills.Hellfire, "área, secundaria", 60, 1),
        new(BalanceSkills.PowerWave, "un objetivo, secundaria", 60, 3),
        new(BalanceSkills.AquaBeam, "área, secundaria", 60, 3),
        new(BalanceSkills.Inferno, "área, secundaria", 60, 1),
        new(BalanceSkills.EnergyBall, "un objetivo, secundaria", 60, 3),
        new(BalanceSkills.Nova, "un objetivo, secundaria", 60, 3),
        new(BalanceSkills.Lance, "un objetivo, secundaria", 60, 3),
    };

    /// <summary>
    /// <summary>
    /// The dark lord's kit. Like the knight, his reference is not a single skill: it is the class plus its raven,
    /// which is contracted at the usual 30 seconds together. Every skill below is therefore contracted slower on
    /// its own, so that the sum lands on the reference - see <c>docs/pve-balance/02-kits-por-clase.md</c>.
    /// </summary>
    /// <remarks>
    /// Fire Scream is the best single target skill of the kit even though Force Wave reaches two tiles less,
    /// which looks like a break of the "less range, more damage" rule and is not: Force Wave is the skill every
    /// dark lord carries from his scepter, and Fire Scream costs 150 leadership and 70 energy to learn. The
    /// second axis is what you paid for it, and it only bends the first one by ten seconds.
    /// </remarks>
    private static readonly IReadOnlyList<SkillContract> LordEmperor = new List<SkillContract>
    {
        new(BalanceSkills.FireScream, "un objetivo (principal)", 50, 3),
        new(BalanceSkills.ForceWave, "un objetivo, la del cetro", 60, 3),
        new(BalanceSkills.FireBurst, "spot (la única de área)", 60, 3),
        new(BalanceSkills.ChaoticDiseier, "un objetivo, secundaria", 70, 3),
        new(BalanceSkills.ElectricSpike, "un objetivo, a distancia", 80, 5),
        new(BalanceSkills.Earthshake, "área, sólo montado", 80, 5),
        new(BalanceSkills.Force, "inicial", 100, 3),
    };

    /// <summary>
    /// The summoner's kit. It is the first one which is not sorted by range - every skill she has reaches six
    /// tiles - but by <b>which hand pays for it</b>. The stick raises the wizardry half through
    /// <c>Stats.StaffRise</c>; the book raises the curse half through <c>Stats.BookRise</c>, and it is also what
    /// grants the curse skill at all, at the price of the shield slot.
    /// </summary>
    /// <remarks>
    /// The three book skills are contracted faster than Lightning Shock, the area skill the stick carries on its
    /// own: that gap is what the left hand is being paid for. They are also the only skills in the game whose
    /// animation is fixed at 1.76 seconds - <c>PLAYER_SKILL_SUMMON</c> takes no speed term - so what they owe can
    /// only be paid in damage, the same way Rageful Blow's is.
    /// </remarks>
    private static readonly IReadOnlyList<SkillContract> DimensionMaster = new List<SkillContract>
    {
        new(BalanceSkills.ChainLightning, "un objetivo (referencia)", 30, 3),
        new(BalanceSkills.DrainLife, "un objetivo, secundaria", 45, 3),
        new(BalanceSkills.Explosion, "área del libro (fuego)", 45, 3),
        new(BalanceSkills.Requiem, "área del libro (viento)", 45, 3),
        new(BalanceSkills.Pollution, "área del libro (rayo, la más ancha)", 50, 3),
        new(BalanceSkills.LightningShock, "área del báculo, sin libro", 60, 3),
        new(BalanceSkills.Meteorite, "un objetivo, secundaria", 60, 3),
        new(BalanceSkills.FireBall, "un objetivo, secundaria", 60, 3),
        new(BalanceSkills.Ice, "un objetivo, secundaria", 60, 3),
        new(BalanceSkills.PowerWave, "un objetivo, secundaria", 60, 3),
        new(BalanceSkills.Lance, "un objetivo, secundaria", 60, 3),
    };

    /// <summary>
    /// Gets the archetype of a class whose times the contract is verified against.
    /// </summary>
    /// <param name="className">The name of the class.</param>
    /// <returns>The name of the archetype, or <c>null</c> when the class has no contract.</returns>
    /// <remarks>
    /// One class can spend its points in several ways and they do not all kill at the same speed - the elf's pure
    /// agility build is about a sixth faster than the one which also buys strength, because agility feeds both her
    /// damage and her attack speed. The contract is checked against one of them, and the others are measured and
    /// reported. Which build is the official one belongs to WP1 of the plan; until that document exists this is
    /// the archery split for the elf and the pure strength one for the knight, because strength is the stat the
    /// class is supposed to buy for damage.
    /// </remarks>
    public static string? ReferenceArchetypeFor(string className)
    {
        return className switch
        {
            "High Elf" => "arqueria",
            "Blade Master" => "fuerza",
            "Grand Master" => "energia",
            "Lord Emperor" => "fuerza",

            // The book she is checked against is the best one that exists, the Lagle. The other two are a tier
            // below it and are measured and reported, not contracted: which book a summoner owns is the item
            // ladder of the class, not a different promise.
            "Dimension Master" => "libro",
            _ => null,
        };
    }

    /// <summary>
    /// Gets the contract of a class, or an empty list when its kit has not been decided yet.
    /// </summary>
    /// <param name="className">The name of the class.</param>
    /// <returns>The contract.</returns>
    public static IReadOnlyList<SkillContract> For(string className)
    {
        return className switch
        {
            "High Elf" => HighElf,
            "Blade Master" => BladeMaster,
            "Grand Master" => GrandMaster,
            "Lord Emperor" => LordEmperor,
            "Dimension Master" => DimensionMaster,
            _ => Array.Empty<SkillContract>(),
        };
    }

    /// <summary>
    /// Gets the combo contracts of a class, empty when the class has no combo.
    /// </summary>
    /// <param name="className">The name of the class.</param>
    /// <returns>The contract.</returns>
    public static IReadOnlyList<ComboContract> CombosFor(string className)
    {
        return className switch
        {
            "Blade Master" => BladeMasterCombos,
            _ => Array.Empty<ComboContract>(),
        };
    }
}
