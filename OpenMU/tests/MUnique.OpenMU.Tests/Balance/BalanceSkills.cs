// <copyright file="BalanceSkills.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Balance;

/// <summary>
/// The numbers of the skills the balance harnesses name.
/// </summary>
/// <remarks>
/// They mirror <c>MUnique.OpenMU.Persistence.Initialization.Skills.SkillNumber</c>, which is internal to its
/// assembly and only shared with the initialization tests. The numbers are the game's own and do not move; a
/// wrong one here fails loudly, because every lookup which uses them throws when the skill is not found.
/// </remarks>
public static class BalanceSkills
{
    /// <summary>The wizard's Poison.</summary>
    public const short Poison = 1;

    /// <summary>The wizard's Meteorite.</summary>
    public const short Meteorite = 2;

    /// <summary>The wizard's Lightning.</summary>
    public const short Lightning = 3;

    /// <summary>The wizard's Fire Ball.</summary>
    public const short FireBall = 4;

    /// <summary>The wizard's Flame.</summary>
    public const short Flame = 5;

    /// <summary>The wizard's Ice.</summary>
    public const short Ice = 7;

    /// <summary>The wizard's Twister.</summary>
    public const short Twister = 8;

    /// <summary>The wizard's Evil Spirit, the area skill of his kit which reaches furthest.</summary>
    public const short EvilSpirit = 9;

    /// <summary>The wizard's Hellfire.</summary>
    public const short Hellfire = 10;

    /// <summary>The wizard's Power Wave.</summary>
    public const short PowerWave = 11;

    /// <summary>The wizard's Aqua Beam.</summary>
    public const short AquaBeam = 12;

    /// <summary>The wizard's single target skill, which the client calls "Blast".</summary>
    public const short Cometfall = 13;

    /// <summary>The wizard's Inferno.</summary>
    public const short Inferno = 14;

    /// <summary>The Grand Master's Soul Barrier.</summary>
    public const short SoulBarrier = 16;

    /// <summary>The wizard's Energy Ball.</summary>
    public const short EnergyBall = 17;

    /// <summary>The knight's Falling Slash, the first of the five which can open a combo.</summary>
    public const short FallingSlash = 19;

    /// <summary>The knight's Lunge.</summary>
    public const short Lunge = 20;

    /// <summary>The knight's Uppercut.</summary>
    public const short Uppercut = 21;

    /// <summary>The knight's Cyclone.</summary>
    public const short Cyclone = 22;

    /// <summary>The knight's Slash.</summary>
    public const short Slash = 23;

    /// <summary>The elf's Triple Shot.</summary>
    public const short TripleShot = 24;

    /// <summary>The elf's Greater Defense.</summary>
    public const short GreaterDefense = 27;

    /// <summary>The elf's Greater Damage.</summary>
    public const short GreaterDamage = 28;

    /// <summary>The wizard's Decay, the tightest of the three area skills of his kit.</summary>
    public const short Decay = 38;

    /// <summary>The wizard's Ice Storm, the widest of the three area skills of his kit.</summary>
    public const short IceStorm = 39;

    /// <summary>The wizard's Nova.</summary>
    public const short Nova = 40;

    /// <summary>The knight's Twisting Slash.</summary>
    public const short TwistingSlash = 41;

    /// <summary>The Blade Master's Rageful Blow.</summary>
    public const short RagefulBlow = 42;

    /// <summary>The Blade Master's Death Stab.</summary>
    public const short DeathStab = 43;

    /// <summary>The knight's Crescent Moon Slash.</summary>
    public const short CrescentMoonSlash = 44;

    /// <summary>The wizard's Lance.</summary>
    public const short Lance = 45;

    /// <summary>The elf's Starfall.</summary>
    public const short Starfall = 46;

    /// <summary>The knight's Impale.</summary>
    public const short Impale = 47;

    /// <summary>The Blade Master's Swell Life.</summary>
    public const short SwellLife = 48;

    /// <summary>The knight's Fire Breath.</summary>
    public const short FireBreath = 49;

    /// <summary>The elf's Ice Arrow.</summary>
    public const short IceArrow = 51;

    /// <summary>The elf's Penetration.</summary>
    public const short Penetration = 52;

    /// <summary>The Lord Emperor's Force, the starter skill of the class.</summary>
    public const short Force = 60;

    /// <summary>The Lord Emperor's Fire Burst, which bursts around the target it is aimed at.</summary>
    public const short FireBurst = 61;

    /// <summary>
    /// The Lord Emperor's Earthshake, which the client only lets him cast while he rides the dark horse.
    /// </summary>
    public const short Earthshake = 62;

    /// <summary>The Lord Emperor's Increase Critical Damage.</summary>
    public const short IncreaseCriticalDamage = 64;

    /// <summary>The Lord Emperor's Electric Spike.</summary>
    public const short ElectricSpike = 65;

    /// <summary>The Lord Emperor's Force Wave, the skill his scepter is built around.</summary>
    public const short ForceWave = 66;

    /// <summary>The Lord Emperor's Fire Blast.</summary>
    public const short FireBlast = 74;

    /// <summary>The elf's Infinity Arrow.</summary>
    public const short InfinityArrow = 77;

    /// <summary>The Lord Emperor's Fire Scream, whose animation throws three streams of fire forward.</summary>
    public const short FireScream = 78;

    /// <summary>
    /// The Dimension Master's Drain Life, the first attacking skill her stick gets.
    /// </summary>
    public const short DrainLife = 214;

    /// <summary>
    /// The Dimension Master's Chain Lightning, the single target reference of her kit.
    /// </summary>
    public const short ChainLightning = 215;

    /// <summary>The Dimension Master's Damage Reflection.</summary>
    public const short DamageReflection = 217;

    /// <summary>
    /// The curse skill the Book of Sahamutt grants. The three books are the only items in the game which still
    /// hand a skill over on equip, so this one only exists while that book is in the left hand.
    /// </summary>
    public const short Explosion = 223;

    /// <summary>The curse skill the Book of Neil grants.</summary>
    public const short Requiem = 224;

    /// <summary>The curse skill the Book of Lagle grants, the widest of the three.</summary>
    public const short Pollution = 225;

    /// <summary>
    /// The Dimension Master's Lightning Shock, the area skill her stick carries - the one she keeps when she
    /// gives up the book for a shield.
    /// </summary>
    public const short LightningShock = 230;

    /// <summary>The Blade Master's Strike of Destruction.</summary>
    public const short StrikeOfDestruction = 232;

    /// <summary>The Grand Master's Expansion of Wizardry.</summary>
    public const short ExpansionOfWizardry = 233;

    /// <summary>The elf's Multi-Shot.</summary>
    public const short MultiShot = 235;

    /// <summary>The Lord Emperor's Chaotic Diseier.</summary>
    public const short ChaoticDiseier = 238;

    /// <summary>The Fist Master's Increase Health.</summary>
    public const short IncreaseHealth = 267;

    /// <summary>The Fist Master's Increase Block.</summary>
    public const short IncreaseBlock = 268;

    /// <summary>The Duel Master's Blade Rhythm.</summary>
    public const short BladeRhythm = 271;
}
