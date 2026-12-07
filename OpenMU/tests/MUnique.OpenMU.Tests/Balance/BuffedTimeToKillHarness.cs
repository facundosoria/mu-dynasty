// <copyright file="BuffedTimeToKillHarness.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Balance;

using System.Globalization;
using System.IO;
using System.Text;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Skills;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Measures the scenario the balance contract is written against: a character with the whole party's buffs up,
/// and the answer in <b>seconds to kill</b> instead of damage per use.
/// </summary>
/// <remarks>
/// <para>
/// It is the third harness of the balance work and it is the one which answers the question the other two
/// cannot. <see cref="PveBalanceHarness"/> gives damage per hit, <see cref="PveAreaSkillHarness"/> gives hits
/// per use; neither knows how often a key can be pressed, and neither buffs anybody. Here the damage comes from
/// the real skill action, the buffs come from real casters of every class (see <see cref="PartyBuffs"/>), and
/// the clock comes from the client's own animation model (see <see cref="AttackTiming"/>).
/// </para>
/// <para>
/// Run it with <c>dotnet test --filter FullyQualifiedName~BuffedTimeToKillHarness</c>. It measures the High Elf
/// by default; set <c>PVE_BALANCE_CLASSES</c> to a semicolon separated list of class names to measure others,
/// which only makes sense once their skills are mapped in <see cref="AttackTiming"/>. The report it writes
/// replaces the whole file, so measure every class which belongs in it in one run.
/// </para>
/// </remarks>
[TestFixture]
[Explicit("Measurement tool for the PVE balance work, not an assertion.")]
public class BuffedTimeToKillHarness
{
    /// <summary>
    /// How many times an area skill is used per distance. Its damage per use is the average over these.
    /// </summary>
    private const int Uses = 100;

    /// <summary>
    /// How many combo cycles are run per rotation. One cycle is three skill uses, so this costs three times
    /// what a plain area measurement costs.
    /// </summary>
    private const int ComboCycles = 100;

    /// <summary>
    /// How many hits are rolled for a skill which lands exactly once per use. Those need no action to run, so
    /// they can afford a far larger sample.
    /// </summary>
    private const int Iterations = 20000;

    /// <summary>
    /// How many uses are fired before waiting for their deferred hits to land. See
    /// <see cref="PveAreaSkillHarness"/>: it is a correctness knob, not a performance one.
    /// </summary>
    private const int BatchSize = 10;

    /// <summary>
    /// The refinement level of the weapon, which is the one <c>03-refinamiento.md</c> makes the reference.
    /// </summary>
    private const byte ItemLevel = 13;

    /// <summary>
    /// How many monsters the spot holds. Five is the size <c>02-kits-por-clase.md</c> reasons about when it
    /// decides what an area skill is worth.
    /// </summary>
    private const int SpotSize = 5;

    private static readonly TimeSpan SettleTime = TimeSpan.FromSeconds(1.5);

    private static readonly int[] Distances = { 1, 3, 5 };

    /// <summary>
    /// The skills whose target area is centred on the character instead of on the tile they aim at.
    /// </summary>
    /// <remarks>
    /// The client decides this, not the server: Twisting Slash and Rageful Blow both send
    /// <c>SendRequestMagicContinue(skill, c-&gt;PositionX, c-&gt;PositionY, ...)</c> in <c>ClassAttack.cpp</c> -
    /// their own tile - while Strike of Destruction sends the tile under the cursor. Aiming a self centred skill
    /// at the monster instead would quietly measure a different area than the one the game hits, and with an
    /// effect range of five tiles that is not a rounding difference.
    /// </remarks>
    private static readonly HashSet<short> SelfCentredSkills = new()
    {
        BalanceSkills.TwistingSlash,
        BalanceSkills.RagefulBlow,

        // The wizard's five. ClassAttack.cpp sends c->PositionX / c->PositionY for these and the target tile for
        // Decay, Ice Storm, Flame and Blast - so half his area kit lands on him and half where he points.
        BalanceSkills.Twister,
        BalanceSkills.EvilSpirit,
        BalanceSkills.AquaBeam,
        BalanceSkills.Hellfire,
        BalanceSkills.Inferno,

        // The summoner's Lightning Shock. ClassAttack.cpp sends c->PositionX / c->PositionY with it, unlike her
        // book skills, which send the tile of the target CSummonSystem::SendRequestSummonSkill picked. With a
        // target area fourteen tiles across, aiming it at the monster instead of centring it on her would be
        // measuring a completely different area than the one the game hits.
        BalanceSkills.LightningShock,
    };

    private PveBalanceWorld _world = null!;

    /// <summary>
    /// Builds the world once.
    /// </summary>
    /// <returns>The task.</returns>
    [OneTimeSetUp]
    public async ValueTask SetUpAsync()
    {
        this._world = await PveBalanceWorld.CreateAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Tears the world down.
    /// </summary>
    [OneTimeTearDown]
    public void TearDown()
    {
        this._world?.Dispose();
    }

    /// <summary>
    /// Runs the measurement and writes the report.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task MeasureAsync()
    {
        var classNames = (Environment.GetEnvironmentVariable("PVE_BALANCE_CLASSES") ?? "High Elf")
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var builds = BalanceBuilds.All.Where(b => classNames.Contains(b.ClassName)).ToList();
        if (builds.Count == 0)
        {
            throw new InvalidOperationException($"No build of the roster belongs to a class of '{string.Join(";", classNames)}'.");
        }

        var monsterHealth = (await this._world.CreateReferenceMonsterAsync(BalanceRules.ReferenceMonster).ConfigureAwait(false))
            .Attributes[Stats.MaximumHealth];
        var action = new AreaSkillAttackAction();
        var targetedAction = new TargetedSkillDefaultPlugin();
        var rows = new List<TimeRow>();
        var spotRows = new List<SpotRow>();
        var comboRows = new List<ComboRow>();
        var comboSpotRows = new List<ComboSpotRow>();
        var buffRows = new List<BuffRow>();
        var speedRows = new List<SpeedRow>();
        var ravenRows = new List<RavenRow>();
        var lockedRows = new List<LockedRow>();

        foreach (var build in builds)
        {
            var recorder = new HitRecorder();

            // The self-only buffs of the class have to be learned by the character itself; nobody else can
            // hand them over.
            var selfBuffs = PartyBuffs.All.Where(b => b.SelfCast && b.ClassName == build.ClassName).Select(b => b.Skill).ToList();
            var player = await this._world.CreatePlayerAsync(build, ItemLevel, recorder, selfBuffs).ConfigureAwait(false);

            // Where the character stands before anything moves it. The knight's basic skills walk it onto its
            // target, so the combo measurement has to be able to put it back.
            var playerHome = player.Position;

            var bareAttackSpeed = player.Attributes![Stats.AttackSpeed];
            var bareMagicSpeed = player.Attributes[Stats.MagicSpeed];
            var applied = await this._world.ApplyPartyBuffsAsync(player).ConfigureAwait(false);
            speedRows.Add(new SpeedRow(build, bareAttackSpeed, bareMagicSpeed, player.Attributes[Stats.AttackSpeed], player.Attributes[Stats.MagicSpeed]));

            // The raven, for the class which is contracted together with it. It attacks on its own clock, so it
            // is not a row of the skill table: it is damage per second which runs alongside whatever key the
            // player presses.
            var ravenTarget = await this._world.CreateMonsterAtDistanceAsync(BalanceRules.ReferenceMonster, 1).ConfigureAwait(false);
            if (ravenTarget is not null)
            {
                if (await RavenModel.MeasureAsync(player, ravenTarget, Iterations).ConfigureAwait(false) is { } raven)
                {
                    ravenRows.Add(new RavenRow(build, raven));
                }

                await ravenTarget.DisposeAsync().ConfigureAwait(false);
            }

            if (buffRows.Count == 0)
            {
                buffRows.AddRange(CollectBuffRows(applied));
            }

            foreach (var skill in this._world.GetAttackSkills(build.ClassName))
            {
                if (AttackTiming.For(skill, build.ClassName) is null)
                {
                    continue;
                }

                // A skill the character does not meet the requirements of is not a slower skill: it is one the
                // server refuses outright, in TryConsumeForSkillAsync. The area path already returned zero for
                // those, but the direct path calls CalculateDamageAsync straight and would happily report the
                // damage of a key the player cannot press - so both are filtered here instead.
                if (UnmetRequirementOf(player, skill) is { } unmet)
                {
                    lockedRows.Add(new LockedRow(build, skill, unmet.Attribute!.Designation ?? string.Empty, unmet.MinimumValue, player.Attributes![unmet.Attribute]));
                    TestContext.Progress.WriteLine($"{build.Name}: {skill.Name} skipped - needs {unmet.MinimumValue:N0} {unmet.Attribute!.Designation}.");
                    continue;
                }

                var secondsPerUse = AttackTiming.SecondsPerUse(skill, player.Attributes, build.ClassName)!.Value;
                foreach (var distance in Distances)
                {
                    if (distance > skill.Range)
                    {
                        continue;
                    }

                    var monster = await this._world.CreateMonsterAtDistanceAsync(BalanceRules.ReferenceMonster, distance).ConfigureAwait(false);
                    if (monster is null)
                    {
                        continue;
                    }

                    var (hitsPerUse, damagePerUse) = IsAreaSkill(skill)
                        ? await MeasureAreaAsync(action, player, monster, skill, recorder, this._world).ConfigureAwait(false)
                        : await MeasureDirectAsync(player, monster, skill).ConfigureAwait(false);

                    rows.Add(new TimeRow(build, skill, distance, hitsPerUse, damagePerUse, secondsPerUse, monsterHealth));
                    await monster.DisposeAsync().ConfigureAwait(false);
                }

                // The other half of the question: what the skill is worth against a group, which is the only
                // thing that tells an area skill apart from a single target one.
                if (IsAreaSkill(skill))
                {
                    var spot = await this._world.CreateMonsterSpotAsync(BalanceRules.ReferenceMonster, SpotSize).ConfigureAwait(false);
                    if (spot.Count > 0)
                    {
                        var spotResult = await MeasureSpotAsync(action, player, spot, skill, recorder, this._world).ConfigureAwait(false);
                        spotRows.Add(new SpotRow(build, skill, spot.Count, spotResult.TargetsReached, spotResult.HitsPerUse, spotResult.DamagePerUse, secondsPerUse, monsterHealth));
                        foreach (var monster in spot)
                        {
                            await monster.DisposeAsync().ConfigureAwait(false);
                        }
                    }
                }

                TestContext.Progress.WriteLine($"{build.Name}: {skill.Name} done.");
            }

            // The combos. They are not skills and none of the loops above can see them: what the player presses
            // is three keys in a row, and only the third hit carries the combo bonus.
            foreach (var rotation in ComboRotations.For(build.ClassName))
            {
                if (rotation.Skills.Any(number => this.AnimationOf(player, number) is null))
                {
                    continue;
                }

                var secondsPerCycle = rotation.Skills
                    .Select(number => AttackTiming.SecondsPerUse(this.SkillOf(player, number), player.Attributes!, build.ClassName)!.Value)
                    .Sum();

                var single = await this._world.CreateMonsterAtDistanceAsync(BalanceRules.ReferenceMonster, 1).ConfigureAwait(false);
                if (single is not null)
                {
                    var result = await MeasureComboAsync(action, targetedAction, player, playerHome, new[] { single }, rotation, recorder, this._world).ConfigureAwait(false);
                    comboRows.Add(new ComboRow(build, rotation, 1, result.Completed, result.Cycles, result.HitsPerCycle, result.DamagePerCycle, secondsPerCycle, monsterHealth));
                    await single.DisposeAsync().ConfigureAwait(false);
                }

                var comboSpot = await this._world.CreateMonsterSpotAsync(BalanceRules.ReferenceMonster, SpotSize).ConfigureAwait(false);
                if (comboSpot.Count > 0)
                {
                    var result = await MeasureComboAsync(action, targetedAction, player, playerHome, comboSpot, rotation, recorder, this._world).ConfigureAwait(false);
                    comboSpotRows.Add(new ComboSpotRow(build, rotation, comboSpot.Count, result.TargetsReached, result.HitsPerCycle, result.DamagePerCycle, secondsPerCycle, monsterHealth));
                    foreach (var monster in comboSpot)
                    {
                        await monster.DisposeAsync().ConfigureAwait(false);
                    }
                }

                await player.MoveAsync(playerHome).ConfigureAwait(false);
                TestContext.Progress.WriteLine($"{build.Name}: {rotation.Name} done.");
            }

            await player.DisconnectAsync().ConfigureAwait(false);
        }

        var report = BuildReport(rows, spotRows, comboRows, comboSpotRows, buffRows, speedRows, ravenRows, lockedRows, monsterHealth);
        var path = GetReportPath();
        await File.WriteAllTextAsync(path, report, Encoding.UTF8).ConfigureAwait(false);
        TestContext.Progress.WriteLine($"Report written to {path}");
    }

    private static bool IsAreaSkill(Skill skill)
    {
        return skill.SkillType is SkillType.AreaSkillAutomaticHits or SkillType.AreaSkillExplicitHits or SkillType.AreaSkillExplicitTarget;
    }

    /// <summary>
    /// Gets the tile an area skill is centred on, which is not always the tile the monster stands on.
    /// </summary>
    private static Point AreaCentreFor(Skill skill, Player player, IAttackable aim)
    {
        return SelfCentredSkills.Contains(skill.Number) ? player.Position : aim.Position;
    }

    private static byte RotationTowards(Player player, IAttackable aim)
    {
        return (byte)(player.Position.GetAngleDegreeTo(aim.Position) / 360.0 * 255.0);
    }

    private static void Refill(Player player)
    {
        player.Attributes![Stats.CurrentMana] = player.Attributes[Stats.MaximumMana];
        player.Attributes[Stats.CurrentAbility] = player.Attributes[Stats.MaximumAbility];
        if (player.Inventory?.EquippedAmmunitionItem is { } ammunition)
        {
            ammunition.Durability = ammunition.Definition!.Durability;
            player.Attributes[Stats.AmmunitionAmount] = ammunition.Definition.Durability;
        }
    }

    private static IEnumerable<BuffRow> CollectBuffRows(IReadOnlyList<(PartyBuff Buff, Player Caster)> applied)
    {
        foreach (var (buff, caster) in applied)
        {
            var skillEntry = caster.SkillList!.GetSkill((ushort)buff.Skill)!;
            var duration = skillEntry.PowerUpDuration?.Value ?? 0;
            foreach (var (target, element) in skillEntry.PowerUps ?? [])
            {
                yield return new BuffRow(buff, skillEntry.Skill!.Name.ValueInNeutralLanguage, target.Designation ?? target.ToString() ?? string.Empty, element.Value, element.AggregateType.ToString(), duration);
            }
        }
    }

    private static async ValueTask<(double HitsPerUse, double DamagePerUse)> MeasureAreaAsync(
        AreaSkillAttackAction action,
        Player player,
        Monster monster,
        Skill skill,
        HitRecorder recorder,
        PveBalanceWorld world)
    {
        // A monster which dies stops being a target and the rest of the uses would land on nothing.
        monster.Attributes[Stats.MaximumHealth] = float.MaxValue / 4;
        monster.Attributes[Stats.CurrentHealth] = float.MaxValue / 4;

        var rotation = RotationTowards(player, monster);
        var centre = AreaCentreFor(skill, player, monster);
        recorder.Reset();

        for (var i = 0; i < Uses; i++)
        {
            Refill(player);
            await action.AttackAsync(player, monster.Id, (ushort)skill.Number, centre, rotation, true).ConfigureAwait(false);

            if ((i + 1) % BatchSize == 0)
            {
                await Task.Delay(SettleTime).ConfigureAwait(false);

                // The buffs are refreshed rather than waited on: a measurement takes minutes and the shortest
                // buff of the party lasts one, so half of the sweep would silently run half buffed.
                await world.ApplyPartyBuffsAsync(player).ConfigureAwait(false);
            }
        }

        await Task.Delay(SettleTime).ConfigureAwait(false);
        return ((double)recorder.Hits / Uses, (double)recorder.Damage / Uses);
    }

    /// <summary>
    /// Measures one skill against a group of monsters: how many of them one use reaches, how many hits it lands
    /// in total, and how much damage the whole group takes per use.
    /// </summary>
    /// <remarks>
    /// The skill is aimed at the monster standing right in front of the character, which is where a cone, a line
    /// and a circle all overlap - the same aim a player takes when a group walks into them.
    /// </remarks>
    private static async ValueTask<(double TargetsReached, double HitsPerUse, double DamagePerUse)> MeasureSpotAsync(
        AreaSkillAttackAction action,
        Player player,
        IReadOnlyList<Monster> spot,
        Skill skill,
        HitRecorder recorder,
        PveBalanceWorld world)
    {
        foreach (var monster in spot)
        {
            monster.Attributes[Stats.MaximumHealth] = float.MaxValue / 4;
            monster.Attributes[Stats.CurrentHealth] = float.MaxValue / 4;
        }

        var aim = spot[0];
        var rotation = RotationTowards(player, aim);
        var centre = AreaCentreFor(skill, player, aim);
        recorder.Reset();

        for (var i = 0; i < Uses; i++)
        {
            Refill(player);
            await action.AttackAsync(player, aim.Id, (ushort)skill.Number, centre, rotation, true).ConfigureAwait(false);

            if ((i + 1) % BatchSize == 0)
            {
                await Task.Delay(SettleTime).ConfigureAwait(false);
                await world.ApplyPartyBuffsAsync(player).ConfigureAwait(false);
            }
        }

        await Task.Delay(SettleTime).ConfigureAwait(false);
        return (recorder.DistinctReceivers, (double)recorder.Hits / Uses, (double)recorder.Damage / Uses);
    }

    /// <summary>
    /// Measures one combo: three skills pressed in order, over and over, against one monster or against a spot.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The three uses of a cycle run back to back with nothing between them, because the combo only counts when
    /// the three land inside <c>SkillComboDefinition.MaximumCompletionTime</c> - three seconds. A wait in the
    /// middle would silently turn the measurement into three unrelated skill uses which still produce a number.
    /// <see cref="HitRecorder.Combos"/> is what catches that: it counts the combos the server itself announced,
    /// and the report prints it next to the number of cycles which were run.
    /// </para>
    /// <para>
    /// Everybody is put back where they started at the top of each cycle. The knight's five basic skills carry
    /// <c>MovesToTarget</c> and <c>MovesTarget</c>, so the opener walks the character onto its target and shoves
    /// the target one tile - which is what the game does, and which has to be undone before the next cycle or
    /// the measurement drifts away from the distance it claims to be measuring.
    /// </para>
    /// </remarks>
    private static async ValueTask<ComboMeasurement> MeasureComboAsync(
        AreaSkillAttackAction action,
        TargetedSkillDefaultPlugin targetedAction,
        Player player,
        Point playerHome,
        IReadOnlyList<Monster> targets,
        ComboRotation rotation,
        HitRecorder recorder,
        PveBalanceWorld world)
    {
        foreach (var monster in targets)
        {
            monster.Attributes[Stats.MaximumHealth] = float.MaxValue / 4;
            monster.Attributes[Stats.CurrentHealth] = float.MaxValue / 4;
        }

        var homes = targets.Select(t => t.Position).ToList();
        var aim = targets[0];
        recorder.Reset();

        for (var i = 0; i < ComboCycles; i++)
        {
            await player.MoveAsync(playerHome).ConfigureAwait(false);
            for (var t = 0; t < targets.Count; t++)
            {
                await targets[t].MoveAsync(homes[t]).ConfigureAwait(false);
            }

            foreach (var number in rotation.Skills)
            {
                await UseSkillAsync(action, targetedAction, player, aim, number).ConfigureAwait(false);
            }

            if ((i + 1) % BatchSize == 0)
            {
                await Task.Delay(SettleTime).ConfigureAwait(false);
                await world.ApplyPartyBuffsAsync(player).ConfigureAwait(false);
            }
        }

        await Task.Delay(SettleTime).ConfigureAwait(false);
        return new ComboMeasurement(
            ComboCycles,
            recorder.Combos,
            (double)recorder.Hits / ComboCycles,
            (double)recorder.Damage / ComboCycles,
            recorder.DistinctReceivers);
    }

    /// <summary>
    /// Presses one key: the area action for an area skill, the targeted plug-in for a direct hit. Both of them
    /// register the skill with the combo state machine, and only the right one moves the character the way the
    /// skill says it should.
    /// </summary>
    private static async ValueTask UseSkillAsync(
        AreaSkillAttackAction action,
        TargetedSkillDefaultPlugin targetedAction,
        Player player,
        Monster aim,
        short number)
    {
        var skill = player.SkillList!.GetSkill((ushort)number)?.Skill
                    ?? throw new InvalidOperationException($"The character has not learned skill {number}.");
        Refill(player);

        if (IsAreaSkill(skill))
        {
            await action.AttackAsync(player, aim.Id, (ushort)number, AreaCentreFor(skill, player, aim), RotationTowards(player, aim), true).ConfigureAwait(false);
        }
        else
        {
            await targetedAction.PerformSkillAsync(player, aim, (ushort)number).ConfigureAwait(false);
        }
    }

    private static async ValueTask<(double HitsPerUse, double DamagePerUse)> MeasureDirectAsync(Player player, Monster monster, Skill skill)
    {
        var skillEntry = player.SkillList!.GetSkill((ushort)skill.Number)!;
        var hits = 0L;
        var totalDamage = 0UL;
        for (var i = 0; i < Iterations; i++)
        {
            var hit = await player.CalculateDamageAsync(monster, skillEntry, false).ConfigureAwait(false);
            var damage = hit.HealthDamage + hit.ShieldDamage;
            if (damage > 0)
            {
                hits++;
                totalDamage += damage;
            }
        }

        var hitsPerUse = (double)hits / Iterations * Math.Max((short)1, skill.NumberOfHitsPerAttack);
        var damagePerUse = (double)totalDamage / Iterations * Math.Max((short)1, skill.NumberOfHitsPerAttack);
        return (hitsPerUse, damagePerUse);
    }

    private static string GetReportPath()
    {
        const string reportName = "10-tiempos-con-buffs.md";
        var directory = new DirectoryInfo(TestContext.CurrentContext.WorkDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "docs", "pve-balance");
            if (Directory.Exists(candidate))
            {
                return Path.Combine(candidate, reportName);
            }

            directory = directory.Parent;
        }

        return Path.Combine(TestContext.CurrentContext.WorkDirectory, reportName);
    }

    private static string BuildReport(
        IReadOnlyList<TimeRow> rows,
        IReadOnlyList<SpotRow> spotRows,
        IReadOnlyList<ComboRow> comboRows,
        IReadOnlyList<ComboSpotRow> comboSpotRows,
        IReadOnlyList<BuffRow> buffRows,
        IReadOnlyList<SpeedRow> speedRows,
        IReadOnlyList<RavenRow> ravenRows,
        IReadOnlyList<LockedRow> lockedRows,
        float monsterHealth)
    {
        var culture = CultureInfo.InvariantCulture;
        var report = new StringBuilder();
        report.AppendLine("# 10 — Tiempos de muerte con todos los buffs de party");
        report.AppendLine();
        report.AppendLine("> Generado por `OpenMU/tests/MUnique.OpenMU.Tests/Balance/BuffedTimeToKillHarness.cs`.");
        report.AppendLine("> **No editar a mano: regenerar** con");
        report.AppendLine("> `PVE_BALANCE_CLASSES=\"High Elf;Blade Master\" dotnet test OpenMU/tests/MUnique.OpenMU.Tests --filter FullyQualifiedName~BuffedTimeToKillHarness`.");
        report.AppendLine();
        report.AppendLine("El escenario está definido en [`09-buffs-de-party.md`](09-buffs-de-party.md) y el contrato de");
        report.AppendLine("segundos en [`02-kits-por-clase.md`](02-kits-por-clase.md).");
        report.AppendLine();
        report.AppendLine(culture, $"Condiciones: nivel {BalanceRules.Level}, {BalanceRules.Resets} resets, {BalanceRules.StatPointBudget:N0} puntos, arma T5 común +{ItemLevel},");
        report.AppendLine(culture, $"contra **{BalanceRules.ReferenceMonster}** ({monsterHealth:N0} de vida). Los buffeadores son personajes de las");
        report.AppendLine("mismas condiciones, así que la potencia de cada buff sale de sus propios stats.");
        report.AppendLine();

        report.AppendLine("## Los buffs puestos");
        report.AppendLine();
        report.AppendLine("| Buff | Lo tira | Build | Atributo | Valor | Cómo suma | Duración |");
        report.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var buff in buffRows)
        {
            report.AppendLine(culture, $"| {buff.SkillName} | {buff.Buff.ClassName} | {buff.Buff.ArchetypeName} | {buff.Attribute} | {buff.Value:N3} | {buff.AggregateType} | {buff.DurationSeconds:N0} s |");
        }

        report.AppendLine();
        report.AppendLine("## Velocidad: desnuda contra buffeada");
        report.AppendLine();
        report.AppendLine("La única que mueve la aguja es **Blade Rhythm** del Duel Master, que multiplica las dos velocidades.");
        report.AppendLine();
        report.AppendLine("| Clase | Arquetipo | Vel. ataque | Con buffs | Vel. magia | Con buffs |");
        report.AppendLine("|---|---|---|---|---|---|");
        foreach (var speed in speedRows)
        {
            report.AppendLine(culture, $"| {speed.Build.ClassName} | {speed.Build.ArchetypeName} | {speed.BareAttackSpeed:N0} | {speed.BuffedAttackSpeed:N0} | {speed.BareMagicSpeed:N0} | {speed.BuffedMagicSpeed:N0} |");
        }

        report.AppendLine();
        if (ravenRows.Count > 0)
        {
            report.AppendLine();
            report.AppendLine("## El cuervo");
            report.AppendLine();
            report.AppendLine("El cuervo del Dark Lord no es una fila de la tabla de skills: pega en su propio reloj, en paralelo a");
            report.AppendLine("la tecla que apriete el jugador. Por eso su unidad es **daño por segundo**, y por eso la clase se");
            report.AppendLine("contrata *junto con él* — igual que la referencia del Blade Master es el combo y no una skill.");
            report.AppendLine();
            report.AppendLine(culture, $"El ciclo sale de `RavenCommandManager.AttackDelay` = `max(100; 1500 − velocidad × 10)` ms, y los");
            report.AppendLine(culture, $"golpes por ciclo de su 30 % de ataque en área: `0,7 × 1 + 0,3 × 3` = **{RavenModel.ExpectedHitsPerCycle:N1}**. El daño no está");
            report.AppendLine("modelado: sale de `CalculateDamageAsync` por el mismo `AttackerSurrogate` con el que pega el pet.");
            report.AppendLine();
            report.AppendLine(culture, $"⚠️ Medido con el cuervo a **nivel {RavenModel.MeasuredLevel}**, que es su máximo. Es el techo de su aporte:");
            report.AppendLine("uno de nivel más bajo da menos, y las skills —afinadas contra este número— no crecen para taparlo.");
            report.AppendLine();
            report.AppendLine("| Clase | Arquetipo | Liderazgo | Vel. | Ciclo | Aciertos | Daño/ataque | **Daño/s** | Solo el cuervo |");
            report.AppendLine("|---|---|---|---|---|---|---|---|---|");
            foreach (var raven in ravenRows)
            {
                report.AppendLine(culture, $"| {raven.Build.ClassName} | {raven.Build.ArchetypeName} | {raven.Raven.Leadership:N0} | {raven.Raven.AttackSpeed:N0} | {raven.Raven.Cycle.TotalMilliseconds:N0} ms | {raven.Raven.HitRate:P0} | {raven.Raven.DamagePerAttack:N0} | **{raven.Raven.DamagePerSecond:N0}** | {raven.Raven.SecondsToKill(monsterHealth):N1} s |");
            }

            report.AppendLine();
            report.AppendLine("### El conjunto: skill + cuervo");
            report.AppendLine();
            report.AppendLine("Lo que la clase debe de verdad. `Skill sola` es la columna de arriba; `Conjunto` es");
            report.AppendLine("`vida / (daño por segundo de la skill + daño por segundo del cuervo)`.");
            report.AppendLine();
            report.AppendLine("| Clase | Arquetipo | Skill | Dist | Skill sola | **Conjunto** | Cuánto pone el cuervo |");
            report.AppendLine("|---|---|---|---|---|---|---|");
            foreach (var raven in ravenRows)
            {
                foreach (var row in rows.Where(r => r.Build == raven.Build && double.IsFinite(r.SecondsToKill)))
                {
                    var skillDps = row.DamagePerUse / row.SecondsPerUse;
                    var share = skillDps + raven.Raven.DamagePerSecond > 0
                        ? raven.Raven.DamagePerSecond / (skillDps + raven.Raven.DamagePerSecond)
                        : 0;
                    var together = monsterHealth / (skillDps + raven.Raven.DamagePerSecond);
                    report.AppendLine(culture, $"| {row.Build.ClassName} | {row.Build.ArchetypeName} | {row.Skill.Name} | {row.Distance} | {row.SecondsToKill:N1} s | **{together:N1} s** | {share:P0} |");
                }
            }
        }

        report.AppendLine();
        if (lockedRows.Count > 0)
        {
            report.AppendLine();
            report.AppendLine("## Skills que el personaje no puede lanzar");
            report.AppendLine();
            report.AppendLine("`TryConsumeForSkillAsync` rechaza una skill cuyo requisito de stats no se cumple, y lo hace en");
            report.AppendLine("silencio. El medidor las saltea en vez de reportarlas: una skill bloqueada no es una skill lenta.");
            report.AppendLine();
            report.AppendLine("| Clase | Arquetipo | Skill | Requisito | Pide | Tiene |");
            report.AppendLine("|---|---|---|---|---|---|");
            foreach (var locked in lockedRows)
            {
                report.AppendLine(culture, $"| {locked.Build.ClassName} | {locked.Build.ArchetypeName} | {locked.Skill.Name} | {locked.Attribute} | {locked.Required:N0} | {locked.Has:N0} |");
            }
        }

        report.AppendLine();
        report.AppendLine("## Segundos por skill y por distancia");
        report.AppendLine();
        report.AppendLine("`Seg/uso` sale del modelo de animación del cliente: `golpes de animación / (25 × velocidad de");
        report.AppendLine("reproducción)`, con el enfriamiento de la skill y el mínimo del anti-cheat como pisos.");
        report.AppendLine();
        report.AppendLine("| Clase | Arquetipo | Skill | Dist | Impactos/uso | Daño/uso | Usos para matar | Seg/uso | **Segundos** |");
        report.AppendLine("|---|---|---|---|---|---|---|---|---|");
        foreach (var row in rows)
        {
            report.AppendLine(culture, $"| {row.Build.ClassName} | {row.Build.ArchetypeName} | {row.Skill.Name} | {row.Distance} | {row.HitsPerUse:N2} | {row.DamagePerUse:N0} | {row.UsesToKill:N1} | {row.SecondsPerUse:N2} | **{row.SecondsToKill:N1}** |");
        }

        if (comboRows.Count > 0)
        {
            report.AppendLine();
            report.AppendLine("## Combos");
            report.AppendLine();
            report.AppendLine("Un combo son **tres teclas**, no una: el ciclo entero es lo que se cronometra, y sólo el golpe del");
            report.AppendLine("final cobra el `ComboBonus`. `Seg/ciclo` es la suma de las tres animaciones.");
            report.AppendLine();
            report.AppendLine("**`Completados`** es el control de la medición: son los combos que el propio servidor anunció. Si no");
            report.AppendLine("coincide con `Ciclos`, la secuencia no completó y el número de al lado no es el de un combo.");
            report.AppendLine();
            report.AppendLine("| Clase | Arquetipo | Combo | Dist | Completados | Ciclos | Impactos/ciclo | Daño/ciclo | Ciclos para matar | Seg/ciclo | **Segundos** |");
            report.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var row in comboRows)
            {
                var verdict = row.Completed == row.Cycles ? string.Empty : " ⚠️";
                report.AppendLine(culture, $"| {row.Build.ClassName} | {row.Build.ArchetypeName} | {row.Rotation.Name} | {row.Distance} | {row.Completed:N0}{verdict} | {row.Cycles:N0} | {row.HitsPerCycle:N2} | {row.DamagePerCycle:N0} | {row.CyclesToKill:N1} | {row.SecondsPerCycle:N2} | **{row.SecondsToKill:N1}** |");
            }
        }

        if (comboSpotRows.Count > 0)
        {
            report.AppendLine();
            report.AppendLine(culture, $"### Los combos contra un spot de {SpotSize}");
            report.AppendLine();
            report.AppendLine("Lo mismo, contra el racimo: lo que cambia entre un final y otro es a cuántos les llega el último golpe.");
            report.AppendLine();
            report.AppendLine("| Clase | Arquetipo | Combo | Alcanzados | Impactos/ciclo | Daño/ciclo | **Limpiar el spot** | Seg/monstruo |");
            report.AppendLine("|---|---|---|---|---|---|---|---|");
            foreach (var row in comboSpotRows)
            {
                report.AppendLine(culture, $"| {row.Build.ClassName} | {row.Build.ArchetypeName} | {row.Rotation.Name} | {row.TargetsReached:N0} de {row.SpotSize} | {row.HitsPerCycle:N2} | {row.DamagePerCycle:N0} | **{row.SecondsToClear:N1} s** | {row.SecondsPerMonster:N1} s |");
            }
        }

        report.AppendLine();
        report.AppendLine(culture, $"## Rendimiento de área: un spot de {SpotSize} monstruos");
        report.AppendLine();
        report.AppendLine("Lo que la tabla de arriba **no** dice: contra un solo objetivo, una skill de área rinde por uno.");
        report.AppendLine(culture, $"Acá hay {SpotSize} monstruos en cruz alrededor de un punto a **2 casillas** del personaje —uno al centro, uno a");
        report.AppendLine("cada lado, uno delante y uno detrás—, y la skill apunta al del centro. La forma importa: una fila");
        report.AppendLine("favorece al cono y una columna favorece a la línea; el racimo le da algo que pegar a las dos.");
        report.AppendLine();
        report.AppendLine("- **Alcanzados**: a cuántos monstruos distintos del spot les llega. Eso es lo que la vuelve de área.");
        report.AppendLine("- **Seg/monstruo**: cuánto sale cada muerte en el spot; se compara contra los segundos de la skill");
        report.AppendLine("  a un solo objetivo, y ese cociente es el **rendimiento**.");
        report.AppendLine();
        report.AppendLine("| Clase | Arquetipo | Skill | Alcanzados | Impactos/uso | Daño/uso | **Limpiar el spot** | Seg/monstruo | 1 objetivo | Rendimiento |");
        report.AppendLine("|---|---|---|---|---|---|---|---|---|---|");
        foreach (var spot in spotRows)
        {
            // The same skill's best single target time, which is the alternative the player has: pulling them
            // one by one instead of taking the group at once.
            var single = rows
                .Where(r => r.Build == spot.Build && r.Skill.Number == spot.Skill.Number && double.IsFinite(r.SecondsToKill))
                .Select(r => r.SecondsToKill)
                .DefaultIfEmpty(double.NaN)
                .Min();
            var yield = double.IsFinite(single) && spot.SecondsPerMonster > 0 ? single / spot.SecondsPerMonster : double.NaN;
            report.AppendLine(culture, $"| {spot.Build.ClassName} | {spot.Build.ArchetypeName} | {spot.Skill.Name} | {spot.TargetsReached:N0} de {spot.SpotSize} | {spot.HitsPerUse:N2} | {spot.DamagePerUse:N0} | **{spot.SecondsToClear:N1} s** | {spot.SecondsPerMonster:N1} s | {single:N1} s | {(double.IsFinite(yield) ? $"{yield:N2}x" : "—")} |");
        }

        report.AppendLine();
        report.AppendLine("## Contra el contrato");
        report.AppendLine();
        report.AppendLine("`Factor` es por cuánto hay que multiplicar el daño de la skill para llegar al objetivo: es");
        report.AppendLine("directamente el cambio que hay que hacerle a su multiplicador, porque el daño escala lineal con él.");
        report.AppendLine();
        report.AppendLine("La fila de la build de referencia de cada clase es la que manda; las otras se miden y se");
        report.AppendLine("informan, porque no todas las builds de una clase matan a la misma velocidad.");
        report.AppendLine();
        report.AppendLine("| Clase | Build | Skill | Rol | Objetivo | Dist | Medido | Desvío | Factor |");
        report.AppendLine("|---|---|---|---|---|---|---|---|---|");
        foreach (var build in rows.Select(r => r.Build).Concat(comboRows.Select(r => r.Build)).Distinct())
        {
            var isReference = BalanceContract.ReferenceArchetypeFor(build.ClassName) == build.ArchetypeName;
            var buildLabel = isReference ? $"**{build.ArchetypeName}**" : $"{build.ArchetypeName} (informativa)";
            foreach (var contract in BalanceContract.CombosFor(build.ClassName))
            {
                var row = comboRows.FirstOrDefault(r => r.Build == build && r.Rotation.Name == contract.Rotation && r.Distance == contract.ReferenceDistance);
                report.AppendLine(ContractLine(build.ClassName, buildLabel, contract.Rotation, contract.Role, contract.TargetSeconds, contract.ReferenceDistance, row?.SecondsToKill));
            }

            foreach (var contract in BalanceContract.For(build.ClassName))
            {
                var row = rows.FirstOrDefault(r => r.Build == build && r.Skill.Number == contract.Skill && r.Distance == contract.ReferenceDistance);
                var skillName = rows.FirstOrDefault(r => r.Skill.Number == contract.Skill)?.Skill.Name.ValueInNeutralLanguage ?? contract.Skill.ToString(culture);
                report.AppendLine(ContractLine(build.ClassName, buildLabel, skillName, contract.Role, contract.TargetSeconds, contract.ReferenceDistance, row?.SecondsToKill));
            }
        }

        return report.ToString();
    }

    private static string ContractLine(string className, string buildLabel, string what, string role, int targetSeconds, int distance, double? measured)
    {
        var culture = CultureInfo.InvariantCulture;
        if (measured is not { } seconds || !double.IsFinite(seconds))
        {
            return $"| {className} | {buildLabel} | {what} | {role} | {targetSeconds} s | {distance} | — | — | — |";
        }

        var deviation = (seconds / targetSeconds) - 1;
        var factor = seconds / targetSeconds;
        var verdict = Math.Abs(deviation) <= BalanceContract.Tolerance ? " ✅" : " ⚠️";
        return string.Format(
            culture,
            "| {0} | {1} | {2} | {3} | {4} s | {5} | {6:N1} s{7} | {8:+0.0 %;-0.0 %;0.0 %} | ×{9:N3} |",
            className,
            buildLabel,
            what,
            role,
            targetSeconds,
            distance,
            seconds,
            verdict,
            deviation,
            factor);
    }

    /// <summary>
    /// Gets the requirement of a skill the character does not meet, if there is one.
    /// </summary>
    private static AttributeRequirement? UnmetRequirementOf(Player player, Skill skill)
    {
        return skill.Requirements.FirstOrDefault(r => r.Attribute is not null && r.MinimumValue > player.Attributes![r.Attribute]);
    }

    private Skill SkillOf(Player player, short number)
    {
        return player.SkillList!.GetSkill((ushort)number)?.Skill
               ?? throw new InvalidOperationException($"'{player.SelectedCharacter?.Name}' has not learned skill {number}.");
    }

    private AttackTiming.SkillAnimation? AnimationOf(Player player, short number)
    {
        return AttackTiming.For(this.SkillOf(player, number), player.SelectedCharacter?.CharacterClass?.Name.ValueInNeutralLanguage);
    }

    private sealed record TimeRow(BalanceBuild Build, Skill Skill, int Distance, double HitsPerUse, double DamagePerUse, double SecondsPerUse, float MonsterHealth)
    {
        public double UsesToKill => this.DamagePerUse > 0 ? this.MonsterHealth / this.DamagePerUse : double.PositiveInfinity;

        public double SecondsToKill => this.UsesToKill * this.SecondsPerUse;
    }

    /// <summary>
    /// One skill measured against a group instead of against a single monster.
    /// </summary>
    /// <param name="Build">The build under test.</param>
    /// <param name="Skill">The skill.</param>
    /// <param name="SpotSize">How many monsters the spot held.</param>
    /// <param name="TargetsReached">How many different monsters of the spot the skill ever hit.</param>
    /// <param name="HitsPerUse">How many hits one use lands in total, across every target.</param>
    /// <param name="DamagePerUse">How much damage the whole group takes per use.</param>
    /// <param name="SecondsPerUse">How long one use takes.</param>
    /// <param name="MonsterHealth">The health of one monster.</param>
    private sealed record SpotRow(BalanceBuild Build, Skill Skill, int SpotSize, double TargetsReached, double HitsPerUse, double DamagePerUse, double SecondsPerUse, float MonsterHealth)
    {
        /// <summary>
        /// Gets how many seconds it takes to leave the whole spot dead.
        /// </summary>
        public double SecondsToClear => this.DamagePerUse > 0
            ? this.SpotSize * this.MonsterHealth / this.DamagePerUse * this.SecondsPerUse
            : double.PositiveInfinity;

        /// <summary>
        /// Gets how many seconds the spot costs per monster killed.
        /// </summary>
        public double SecondsPerMonster => this.SecondsToClear / this.SpotSize;
    }

    private sealed record ComboMeasurement(int Cycles, long Completed, double HitsPerCycle, double DamagePerCycle, double TargetsReached);

    private sealed record ComboRow(BalanceBuild Build, ComboRotation Rotation, int Distance, long Completed, int Cycles, double HitsPerCycle, double DamagePerCycle, double SecondsPerCycle, float MonsterHealth)
    {
        public double CyclesToKill => this.DamagePerCycle > 0 ? this.MonsterHealth / this.DamagePerCycle : double.PositiveInfinity;

        public double SecondsToKill => this.CyclesToKill * this.SecondsPerCycle;
    }

    private sealed record ComboSpotRow(BalanceBuild Build, ComboRotation Rotation, int SpotSize, double TargetsReached, double HitsPerCycle, double DamagePerCycle, double SecondsPerCycle, float MonsterHealth)
    {
        public double SecondsToClear => this.DamagePerCycle > 0
            ? this.SpotSize * this.MonsterHealth / this.DamagePerCycle * this.SecondsPerCycle
            : double.PositiveInfinity;

        public double SecondsPerMonster => this.SecondsToClear / this.SpotSize;
    }

    private sealed record BuffRow(PartyBuff Buff, string SkillName, string Attribute, float Value, string AggregateType, float DurationSeconds);

    private sealed record SpeedRow(BalanceBuild Build, float BareAttackSpeed, float BareMagicSpeed, float BuffedAttackSpeed, float BuffedMagicSpeed);

    private sealed record RavenRow(BalanceBuild Build, RavenMeasurement Raven);

    private sealed record LockedRow(BalanceBuild Build, Skill Skill, string Attribute, float Required, float Has);
}
