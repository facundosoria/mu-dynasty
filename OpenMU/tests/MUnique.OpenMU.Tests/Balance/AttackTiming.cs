// <copyright file="AttackTiming.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Balance;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// How often a skill can be used, in the client's own terms.
/// </summary>
/// <remarks>
/// <para>
/// This closes the gap <c>06-plan-de-validacion.md</c> calls the critical one: the server never sets the pace,
/// the client's animation does, so a measurement in damage per use cannot be turned into seconds without it.
/// Everything here mirrors the client, and every constant has its source next to it:
/// </para>
/// <list type="bullet">
/// <item><c>SetAttackSpeed</c> in <c>MuMain/src/source/Engine/Object/ZzzCharacter.cpp</c> sets one play speed
/// per animation action: a base plus the character's attack or magic speed times a factor - or, for a couple of
/// actions, a constant which no speed stat ever touches;</item>
/// <item><c>BMD::PlayAnimation</c> in <c>MuMain/src/source/Render/Models/ZzzBMD.cpp</c> advances the animation
/// by <c>PlaySpeed * FPS_ANIMATION_FACTOR</c> per rendered frame, and <c>CalcFPS</c> in <c>ZzzAI.cpp</c> sets
/// that factor to <c>REFERENCE_FPS / FPS</c> - so an action advances <c>25 * PlaySpeed</c> keys per second
/// whatever the frame rate is, as long as it is at least the reference 25;</item>
/// <item>the key count and the index of each action come from <c>Player.bmd</c> itself, read with a parser
/// which mirrors <c>BMD::Open2</c> and which lands exactly on the last byte of the file - the check that says
/// the layout was walked correctly and the numbers are not the accident of a wrong offset.</item>
/// </list>
/// <para>
/// One use of a skill is one run of its animation, so it takes <c>keys / (25 * PlaySpeed)</c> seconds. On top of
/// that come the two ceilings which can be slower still: the skill's own cooldown, and the anti-cheat minimum
/// interval the server enforces.
/// </para>
/// </remarks>
public static class AttackTiming
{
    /// <summary>
    /// The frame rate the client's animation clock is expressed in (<c>REFERENCE_FPS</c> in <c>ZzzAI.h</c>).
    /// </summary>
    public const double ReferenceFps = 25.0;

    /// <summary>
    /// The anti-cheat minimum interval between two attacks, mirrored from <c>SpeedHackDetectConfiguration</c>.
    /// </summary>
    public const double SpeedHackMinIntervalMs = 60.0;

    /// <summary>
    /// The base delay the attack speed is subtracted from, mirrored from <c>SpeedHackDetectConfiguration</c>.
    /// </summary>
    public const double SpeedHackBaseDelayMs = 450.0;

    /// <summary>
    /// How many milliseconds one point of attack speed shaves off that minimum interval.
    /// </summary>
    public const double SpeedHackScalingFactor = 1.2;

    /// <summary>
    /// The animation of the elf's bow attack: <c>PLAYER_ATTACK_BOW</c>, index 50, seven keys, play speed
    /// <c>0.30 + attack speed * 0.004</c>. Triple Shot, Penetration and Ice Arrow all run it - each of them
    /// ends in <c>SetPlayerAttack</c> in the client.
    /// </summary>
    public static readonly SkillAnimation BowAttack = new(0.30f, 7, AnimationSpeedSource.AttackSpeed);

    /// <summary>
    /// The animation of the female casting pose: <c>PLAYER_SKILL_ELF1</c>, index 150, six keys, play speed
    /// <c>0.25 + magic speed * 0.004</c>. Multi-Shot runs it, because the client sends it through
    /// <c>SetPlayerMagic</c> and not through the bow path.
    /// </summary>
    public static readonly SkillAnimation ElfCast = new(0.25f, 6, AnimationSpeedSource.MagicSpeed);

    /// <summary>
    /// The animation of the raised bow shot: <c>PLAYER_ATTACK_BOW_UP</c>, index 130, seven keys, same play
    /// speed as the bow attack. Starfall runs it, through <c>SetPlayerHighBowAttack</c>.
    /// </summary>
    public static readonly SkillAnimation HighBowAttack = new(0.30f, 7, AnimationSpeedSource.AttackSpeed);

    /// <summary>
    /// The animation of the male casting pose: <c>PLAYER_SKILL_HAND1</c> and <c>PLAYER_SKILL_HAND2</c>, indexes
    /// 146 and 147, six keys each, play speed <c>0.29 + magic speed * 0.002</c>. Almost the whole wizard kit runs
    /// it.
    /// </summary>
    public static readonly SkillAnimation WizardCast = new(0.29f, 6, AnimationSpeedSource.HalvedMagicSpeed);

    /// <summary>
    /// The animation <c>PLAYER_SKILL_FLASH</c>, index 152, thirteen keys, play speed
    /// <c>0.40 + magic speed * 0.002</c>. Twice the keys of the ordinary cast and a slower base speed with it.
    /// </summary>
    /// <remarks>
    /// Two classes run it: the wizard's Aqua Beam and the dark lord's Electric Spike. They are the same client
    /// action, so they take the same time per use for the same magic speed.
    /// </remarks>
    public static readonly SkillAnimation FlashCast = new(0.40f, 13, AnimationSpeedSource.HalvedMagicSpeed);

    /// <summary>
    /// The animation Inferno runs: <c>PLAYER_SKILL_INFERNO</c>, index 153, thirteen keys, play speed
    /// <c>0.60 + magic speed * 0.002</c>.
    /// </summary>
    public static readonly SkillAnimation InfernoCast = new(0.60f, 13, AnimationSpeedSource.HalvedMagicSpeed);

    /// <summary>
    /// The animation Hellfire runs: <c>PLAYER_SKILL_HELL</c>, index 154, eighteen keys, play speed
    /// <c>0.50 + magic speed * 0.002</c>. The longest animation of the kit by a wide margin.
    /// </summary>
    public static readonly SkillAnimation HellfireCast = new(0.50f, 18, AnimationSpeedSource.HalvedMagicSpeed);

    /// <summary>
    /// The action of Falling Slash: <c>PLAYER_ATTACK_SKILL_SWORD1</c>, index 60, eight keys.
    /// </summary>
    /// <remarks>
    /// The knight's five basic skills run one action each, <c>PLAYER_ATTACK_SKILL_SWORD1</c> to <c>SWORD5</c>,
    /// picked in <c>SkillCast.cpp</c> as <c>PLAYER_ATTACK_SKILL_SWORD1 + skill - AT_SKILL_FALLING_SLASH</c>.
    /// They are not interchangeable: each has its own base play speed, and this one has a key more than the
    /// other four.
    /// </remarks>
    public static readonly SkillAnimation FallingSlashSwing = new(0.30f, 8, AnimationSpeedSource.AttackSpeed);

    /// <summary>The action of Lunge: <c>PLAYER_ATTACK_SKILL_SWORD2</c>, index 61, seven keys.</summary>
    public static readonly SkillAnimation LungeSwing = new(0.30f, 7, AnimationSpeedSource.AttackSpeed);

    /// <summary>The action of Uppercut: <c>PLAYER_ATTACK_SKILL_SWORD3</c>, index 62, seven keys.</summary>
    public static readonly SkillAnimation UppercutSwing = new(0.27f, 7, AnimationSpeedSource.AttackSpeed);

    /// <summary>The action of Cyclone: <c>PLAYER_ATTACK_SKILL_SWORD4</c>, index 63, seven keys.</summary>
    public static readonly SkillAnimation CycloneSwing = new(0.30f, 7, AnimationSpeedSource.AttackSpeed);

    /// <summary>
    /// The action of Slash: <c>PLAYER_ATTACK_SKILL_SWORD5</c>, index 64, seven keys. The fastest of the five,
    /// which is what makes it the natural opener of a combo.
    /// </summary>
    public static readonly SkillAnimation SlashSwing = new(0.24f, 7, AnimationSpeedSource.AttackSpeed);

    /// <summary>
    /// The spin of Twisting Slash: <c>PLAYER_ATTACK_SKILL_WHEEL</c>, index 65, thirteen keys. It is the longest
    /// animation of the knight's kit by a wide margin, and that is the price of the skill which hits everything
    /// around the character.
    /// </summary>
    public static readonly SkillAnimation WheelSpin = new(0.24f, 13, AnimationSpeedSource.AttackSpeed);

    /// <summary>
    /// The action of Rageful Blow: <c>PLAYER_ATTACK_SKILL_FURY_STRIKE</c>, index 66, eleven keys, play speed a
    /// flat <c>0.38</c>.
    /// </summary>
    /// <remarks>
    /// Its play speed is a constant in <c>SetAttackSpeed</c>: neither attack speed nor Blade Rhythm move it, so
    /// the skill takes the same 1.16 seconds per use for a naked character and for a fully buffed one. That is
    /// not an oversight to fix here - it is what the client does, and a contract written for this skill can
    /// only be met with damage.
    /// </remarks>
    public static readonly SkillAnimation FuryStrike = new(0.38f, 11, AnimationSpeedSource.Fixed);

    /// <summary>The action of Death Stab: <c>PLAYER_ATTACK_DEATHSTAB</c>, index 71, seven keys.</summary>
    public static readonly SkillAnimation DeathStabThrust = new(0.25f, 7, AnimationSpeedSource.AttackSpeed);

    /// <summary>
    /// The action of Crescent Moon Slash, which the client calls Rush: <c>PLAYER_ATTACK_RUSH</c>, index 137,
    /// seven keys.
    /// </summary>
    public static readonly SkillAnimation RushSwing = new(0.30f, 7, AnimationSpeedSource.AttackSpeed);

    /// <summary>The action of Impale: <c>PLAYER_ATTACK_SKILL_SPEAR</c>, index 70, nine keys.</summary>
    public static readonly SkillAnimation SpearThrust = new(0.30f, 9, AnimationSpeedSource.AttackSpeed);

    /// <summary>
    /// The action of Fire Breath: <c>PLAYER_SKILL_RIDER</c>, index 68, seven keys. The client files the skill
    /// under the dinorant's breath - <c>AT_SKILL_RIDER</c> is skill number 49 - and plays that action.
    /// </summary>
    public static readonly SkillAnimation RiderBreath = new(0.30f, 7, AnimationSpeedSource.AttackSpeed);

    /// <summary>
    /// The action of Strike of Destruction: <c>PLAYER_SKILL_BLOW_OF_DESTRUCTION</c>, index 176, eleven keys,
    /// play speed a flat <c>0.30</c>. Like Rageful Blow it never gets faster, whatever the character's speed.
    /// </summary>
    public static readonly SkillAnimation BlowOfDestruction = new(0.30f, 11, AnimationSpeedSource.Fixed);

    /// <summary>
    /// The action almost the whole dark lord kit runs: <c>PLAYER_ATTACK_STRIKE</c>, index 80, seven keys, play
    /// speed <c>0.25 + attack speed * 0.004</c>.
    /// </summary>
    /// <remarks>
    /// Force, Force Wave, Fire Burst, Fire Scream and Chaotic Diseier all play this one - the client picks it in
    /// <c>WSclient.cpp</c> for every one of them. Unlike the knight, whose five basics each have their own action
    /// and spread over twelve seconds of contract because of it, the dark lord's kit has no timing spread at all:
    /// those five skills differ only in damage.
    /// <para>
    /// Mounted, the client swaps to <c>PLAYER_ATTACK_RIDE_STRIKE</c> - index 82, six keys, base speed 0.20 -
    /// which is faster on both counts. The harness measures the character on foot, so this is the slower of the
    /// two and the class gains speed from the dark horse on top of whatever is measured here.
    /// </para>
    /// </remarks>
    public static readonly SkillAnimation DarkLordStrike = new(0.25f, 7, AnimationSpeedSource.AttackSpeed);

    /// <summary>
    /// The action of Earthshake: <c>PLAYER_ATTACK_DARKHORSE</c>, index 87, eleven keys, play speed a flat
    /// <c>0.30</c>.
    /// </summary>
    /// <remarks>
    /// A third fixed animation, alongside Rageful Blow and Strike of Destruction: <c>SetAttackSpeed</c> assigns
    /// the constant with no speed term, so the skill takes 11 / (25 * 0.30) = <b>1.47 seconds per use for
    /// everybody</b>, naked or with the whole party buffed. Its contract can only be paid with damage.
    /// <para>
    /// The client also refuses the cast outright unless the character rides the dark horse
    /// (<c>ClassAttack.cpp</c>), which is why the action is the mounted one.
    /// </para>
    /// </remarks>
    public static readonly SkillAnimation DarkHorseQuake = new(0.30f, 11, AnimationSpeedSource.Fixed);

    /// <summary>
    /// The animation Drain Life runs: <c>PLAYER_SKILL_DRAIN_LIFE</c>, index 168, six keys, play speed
    /// <c>0.25 + magic speed * 0.002</c>. <c>UseSkillSummon</c> in <c>SkillCast.cpp</c> picks it.
    /// </summary>
    public static readonly SkillAnimation DrainLifeCast = new(0.25f, 6, AnimationSpeedSource.HalvedMagicSpeed);

    /// <summary>
    /// The animation Chain Lightning runs: <c>PLAYER_SKILL_CHAIN_LIGHTNING</c>, index 160, five keys, play
    /// speed <c>0.25 + magic speed * 0.002</c>. The shortest animation the class has, which is what makes it
    /// the natural single target key.
    /// </summary>
    public static readonly SkillAnimation ChainLightningCast = new(0.25f, 5, AnimationSpeedSource.HalvedMagicSpeed);

    /// <summary>
    /// The animation Lightning Shock runs: <c>PLAYER_SKILL_LIGHTNING_SHOCK</c>, index 185, eleven keys, play
    /// speed <c>0.35 + magic speed * 0.002</c>. Twice the keys of the ordinary cast and a faster base speed,
    /// which nets out slower - the price of the widest area in her kit.
    /// </summary>
    public static readonly SkillAnimation LightningShockCast = new(0.35f, 11, AnimationSpeedSource.HalvedMagicSpeed);

    /// <summary>
    /// The animation the three book skills run: <c>PLAYER_SKILL_SUMMON</c>, index 172, eleven keys, play speed
    /// a flat <c>0.25</c>.
    /// </summary>
    /// <remarks>
    /// A fourth fixed animation, alongside Rageful Blow, Strike of Destruction and Earthshake:
    /// <c>SetAttackSpeed</c> assigns the constant with no speed term, so Explosion, Requiem and Pollution take
    /// 11 / (25 * 0.25) = <b>1.76 seconds per use for everybody</b>, naked or with the whole party buffed. It is
    /// the slowest cadence in the game so far, and it is what the book pays for its damage - no amount of magic
    /// speed shortens it.
    /// <para>
    /// The client also carried a <c>Delay</c> of 4000 ms on these three, on top of the animation. That is a
    /// leftover from the original skills, which summoned an object that dealt its damage over time; here they
    /// are plain area hits, so <c>CustomSkillDefinitions.cpp</c> clears it and the animation is the whole pace.
    /// </para>
    /// </remarks>
    public static readonly SkillAnimation SummonCast = new(0.25f, 11, AnimationSpeedSource.Fixed);

    private static readonly Dictionary<short, SkillAnimation> Animations = new()
    {
        // High Elf.
        { BalanceSkills.TripleShot, BowAttack },
        { BalanceSkills.Penetration, BowAttack },
        { BalanceSkills.IceArrow, BowAttack },
        { BalanceSkills.Starfall, HighBowAttack },
        { BalanceSkills.MultiShot, ElfCast },

        // Grand Master. The client sends almost the whole kit through SetPlayerMagic, which for a male character
        // picks PLAYER_SKILL_HAND1 or HAND2 at random - both six keys, so which one it lands on changes nothing.
        // Aqua Beam, Inferno and Hellfire have a branch of their own in ClassAttack.cpp, with their own action
        // and their own base speed, and that is what makes them the slow end of the class.
        { BalanceSkills.Poison, WizardCast },
        { BalanceSkills.Meteorite, WizardCast },
        { BalanceSkills.Lightning, WizardCast },
        { BalanceSkills.FireBall, WizardCast },
        { BalanceSkills.Flame, WizardCast },
        { BalanceSkills.Ice, WizardCast },
        { BalanceSkills.Twister, WizardCast },
        { BalanceSkills.EvilSpirit, WizardCast },
        { BalanceSkills.PowerWave, WizardCast },
        { BalanceSkills.Cometfall, WizardCast },
        { BalanceSkills.EnergyBall, WizardCast },
        { BalanceSkills.Decay, WizardCast },
        { BalanceSkills.IceStorm, WizardCast },
        { BalanceSkills.Nova, WizardCast },
        { BalanceSkills.Lance, WizardCast },
        { BalanceSkills.AquaBeam, FlashCast },
        { BalanceSkills.Inferno, InfernoCast },
        { BalanceSkills.Hellfire, HellfireCast },

        // Blade Master.
        { BalanceSkills.FallingSlash, FallingSlashSwing },
        { BalanceSkills.Lunge, LungeSwing },
        { BalanceSkills.Uppercut, UppercutSwing },
        { BalanceSkills.Cyclone, CycloneSwing },
        { BalanceSkills.Slash, SlashSwing },
        { BalanceSkills.TwistingSlash, WheelSpin },
        { BalanceSkills.RagefulBlow, FuryStrike },
        { BalanceSkills.DeathStab, DeathStabThrust },
        { BalanceSkills.CrescentMoonSlash, RushSwing },
        { BalanceSkills.Impale, SpearThrust },
        { BalanceSkills.FireBreath, RiderBreath },
        { BalanceSkills.StrikeOfDestruction, BlowOfDestruction },

        // Lord Emperor. Five of these share PLAYER_ATTACK_STRIKE, so the kit has no timing spread at all - the
        // seconds each one owes have to come out of its damage alone. The two exceptions are the two which reach
        // ten tiles: Electric Spike runs the wizard's slow cast, and Earthshake runs a fixed animation which no
        // amount of speed shortens.
        //
        // Fire Blast is deliberately absent. Skill numbers 73 to 75 are the one stretch where the client enum
        // and SkillNumber disagree: the server has ManaRays at 73 and FireBlast at 74, while the client names
        // 73 AT_SKILL_DEATH_CANNON and 74 AT_SKILL_SPACE_SPLIT - and the icon table maps DEATH_CANNON to the
        // fire blast icon, so at least one of the two is matching by name rather than by number. Until that is
        // untangled, the skill has no verified action and the harness skips it instead of inventing one.
        { BalanceSkills.Force, DarkLordStrike },
        { BalanceSkills.ForceWave, DarkLordStrike },
        { BalanceSkills.FireBurst, DarkLordStrike },
        { BalanceSkills.FireScream, DarkLordStrike },
        { BalanceSkills.ChaoticDiseier, DarkLordStrike },
        { BalanceSkills.ElectricSpike, FlashCast },
        { BalanceSkills.Earthshake, DarkHorseQuake },

        // Dimension Master: her skills are in ClassAnimations, because five of them are the wizard's too and she
        // does not play them with his animation.
        { BalanceSkills.DrainLife, DrainLifeCast },
        { BalanceSkills.ChainLightning, ChainLightningCast },
        { BalanceSkills.LightningShock, LightningShockCast },
        { BalanceSkills.Explosion, SummonCast },
        { BalanceSkills.Requiem, SummonCast },
        { BalanceSkills.Pollution, SummonCast },
    };

    /// <summary>
    /// The animations which depend on <b>who</b> casts the skill and not only on which skill it is.
    /// </summary>
    /// <remarks>
    /// <c>SetPlayerMagic</c> in <c>ZzzCharacter.cpp</c> branches on <c>gCharacterManager.IsFemale(c-&gt;Class)</c>:
    /// a female character plays <c>PLAYER_SKILL_ELF1</c> and a male one <c>PLAYER_SKILL_HAND1</c> or
    /// <c>HAND2</c>. The two poses have the same six keys but not the same speed term - the elf pose is the only
    /// casting action in the game which scales with the full magic speed, <c>0.004</c> per point, where every
    /// other one uses the halved copy at <c>0.002</c>. So Meteorite, Fire Ball, Ice, Power Wave and Lance, which
    /// the wizard and the summoner both have, are genuinely faster in her hands, and a single table keyed by
    /// skill number could not say so.
    /// </remarks>
    private static readonly Dictionary<string, Dictionary<short, SkillAnimation>> ClassAnimations = new()
    {
        ["Dimension Master"] = new Dictionary<short, SkillAnimation>
        {
            { BalanceSkills.Meteorite, ElfCast },
            { BalanceSkills.FireBall, ElfCast },
            { BalanceSkills.Ice, ElfCast },
            { BalanceSkills.PowerWave, ElfCast },
            { BalanceSkills.Lance, ElfCast },
        },
    };

    /// <summary>
    /// Which stat, if any, makes an animation play faster.
    /// </summary>
    public enum AnimationSpeedSource
    {
        /// <summary>The play speed grows with <see cref="Stats.AttackSpeed"/>.</summary>
        AttackSpeed,

        /// <summary>The play speed grows with <see cref="Stats.MagicSpeed"/>.</summary>
        MagicSpeed,

        /// <summary>
        /// The play speed grows with <see cref="Stats.MagicSpeed"/> at <b>half</b> the usual rate, and off its
        /// own table of brackets.
        /// </summary>
        /// <remarks>
        /// <c>SetAttackSpeed</c> keeps two scaled copies of the magic speed. <c>MagicSpeed1</c> is the ordinary
        /// one, 0.004 per point, and only <c>PLAYER_SKILL_ELF1</c> uses it. Every other casting action - the two
        /// male poses and the three which Aqua Beam, Inferno and Hellfire run - uses <c>MagicSpeed2</c>, which is
        /// 0.002 per point and has a bracket table of its own. Measuring the wizard with the elf's factor would
        /// make every one of his skills look about a fifth faster than it is.
        /// </remarks>
        HalvedMagicSpeed,

        /// <summary>The play speed is a constant which no speed stat touches.</summary>
        Fixed,
    }

    /// <summary>
    /// Gets the animation a skill plays, or <c>null</c> when it is not one of the mapped ones.
    /// </summary>
    /// <param name="skill">The skill.</param>
    /// <returns>The animation, or <c>null</c>.</returns>
    /// <remarks>
    /// The elf's and the knight's skills are mapped so far. Every other class needs the same reading of its own
    /// branch of <c>SetPlayerAttack</c> / <c>SetPlayerMagic</c> before its times mean anything, and guessing an
    /// animation would produce a number which looks measured and is not.
    /// </remarks>
    public static SkillAnimation? For(Skill skill)
    {
        return For(skill, null);
    }

    /// <summary>
    /// Gets the animation a skill plays in the hands of a given class, or <c>null</c> when it is not one of the
    /// mapped ones.
    /// </summary>
    /// <param name="skill">The skill.</param>
    /// <param name="className">The name of the class casting it, or <c>null</c> to take the shared animation.</param>
    /// <returns>The animation, or <c>null</c>.</returns>
    /// <remarks>
    /// Most skills play the same action for everybody who has them, and those live in one table. The exception is
    /// the casting pose, which the client picks by the sex of the character - see <see cref="ClassAnimations"/>.
    /// </remarks>
    public static SkillAnimation? For(Skill skill, string? className)
    {
        if (className is not null
            && ClassAnimations.TryGetValue(className, out var classSpecific)
            && classSpecific.TryGetValue(skill.Number, out var overridden))
        {
            return overridden;
        }

        return Animations.TryGetValue(skill.Number, out var animation) ? animation : null;
    }

    /// <summary>
    /// Gets how many seconds one use of the skill takes, animation, cooldown and anti-cheat floor included.
    /// </summary>
    /// <param name="skill">The skill.</param>
    /// <param name="attributes">The attributes of the character using it, buffs included.</param>
    /// <returns>The seconds one use takes, or <c>null</c> when the skill has no mapped animation.</returns>
    public static double? SecondsPerUse(Skill skill, IAttributeSystem attributes)
    {
        return SecondsPerUse(skill, attributes, null);
    }

    /// <summary>
    /// Gets how many seconds one use of the skill takes in the hands of a given class, animation, cooldown and
    /// anti-cheat floor included.
    /// </summary>
    /// <param name="skill">The skill.</param>
    /// <param name="attributes">The attributes of the character using it, buffs included.</param>
    /// <param name="className">The name of the class casting it, or <c>null</c> to take the shared animation.</param>
    /// <returns>The seconds one use takes, or <c>null</c> when the skill has no mapped animation.</returns>
    public static double? SecondsPerUse(Skill skill, IAttributeSystem attributes, string? className)
    {
        if (For(skill, className) is not { } animation)
        {
            return null;
        }

        var animationSeconds = animation.Keys / (ReferenceFps * PlaySpeedOf(animation, attributes));

        // The anti-cheat floor reads the attack speed whatever the animation does with it.
        var attackSpeed = attributes[Stats.AttackSpeed];
        var serverFloorSeconds = Math.Max(SpeedHackMinIntervalMs, SpeedHackBaseDelayMs - (attackSpeed * SpeedHackScalingFactor)) / 1000.0;
        return Math.Max(Math.Max(animationSeconds, serverFloorSeconds), skill.CooldownSeconds);
    }

    /// <summary>
    /// Gets the play speed one animation runs at for a given character.
    /// </summary>
    /// <param name="animation">The animation.</param>
    /// <param name="attributes">The attributes of the character, buffs included.</param>
    /// <returns>The play speed, in animation keys per client tick.</returns>
    public static double PlaySpeedOf(SkillAnimation animation, IAttributeSystem attributes)
    {
        return animation.Speed switch
        {
            AnimationSpeedSource.MagicSpeed => PlaySpeed(animation.BaseSpeed, attributes[Stats.MagicSpeed]),
            AnimationSpeedSource.AttackSpeed => PlaySpeed(animation.BaseSpeed, attributes[Stats.AttackSpeed]),
            AnimationSpeedSource.HalvedMagicSpeed => HalvedPlaySpeed(animation.BaseSpeed, attributes[Stats.MagicSpeed]),
            _ => animation.BaseSpeed,
        };
    }

    /// <summary>
    /// Gets the play speed of an animation at a given attack or magic speed, exactly as
    /// <c>SetAttackSpeed</c> computes it.
    /// </summary>
    /// <param name="baseSpeed">The base play speed of the action.</param>
    /// <param name="speed">The character's attack or magic speed.</param>
    /// <returns>The play speed, in animation keys per client tick.</returns>
    /// <remarks>
    /// The two slower brackets are unreachable today: <see cref="Stats.AttackSpeed"/> and
    /// <see cref="Stats.MagicSpeed"/> are both capped at 200 by their own definition. They are here because the
    /// client has them, and because the cap is a server decision which can move.
    /// </remarks>
    public static double PlaySpeed(float baseSpeed, float speed)
    {
        var factor = speed switch
        {
            >= 509 and <= 549 => 0.0026f,
            >= 550 and <= 750 => 0.0017f,
            _ => 0.0040f,
        };

        return baseSpeed + (speed * factor);
    }

    /// <summary>
    /// Gets the play speed of an animation which scales with the client's <c>MagicSpeed2</c>, the halved copy of
    /// the magic speed almost every casting action uses.
    /// </summary>
    /// <param name="baseSpeed">The base play speed of the action.</param>
    /// <param name="magicSpeed">The character's magic speed.</param>
    /// <returns>The play speed, in animation keys per client tick.</returns>
    /// <remarks>
    /// Only the last bracket is reachable today, because <see cref="Stats.MagicSpeed"/> is capped at 200 by its
    /// own definition. The rest are here because the client has them and because the cap is a server decision
    /// which can move.
    /// </remarks>
    public static double HalvedPlaySpeed(float baseSpeed, float magicSpeed)
    {
        var factor = magicSpeed switch
        {
            >= 455 and <= 479 => 0.00247f,
            >= 605 and <= 636 => 0.0019f,
            >= 637 and <= 668 => 0.0018f,
            >= 669 and <= 688 => 0.0017f,
            >= 855 and <= 1040 => 0.00163f,
            >= 1041 and <= 1104 => 0.00155f,
            >= 1301 and <= 1500 => 0.00175f,
            >= 1501 and <= 1524 => 0.0015f,
            >= 1525 and <= 1800 => 0.00145f,
            >= 1801 and <= 1999 => 0.0013f,
            >= 2000 and <= 2167 => 0.00125f,
            >= 2168 and <= 2354 => 0.00115f,
            >= 2855 and <= 3011 => 0.0009f,
            >= 3011 => 0.00081f,
            _ => 0.0020f,
        };

        return baseSpeed + (magicSpeed * factor);
    }

    /// <summary>
    /// One animation of the client's player model.
    /// </summary>
    /// <param name="BaseSpeed">The base play speed the client gives the action before adding the speed stat.</param>
    /// <param name="Keys">How many animation keys the action has in <c>Player.bmd</c>.</param>
    /// <param name="Speed">Which speed stat, if any, makes the action play faster.</param>
    public record SkillAnimation(float BaseSpeed, int Keys, AnimationSpeedSource Speed);
}
