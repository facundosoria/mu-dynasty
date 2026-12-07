// <copyright file="PveBalanceHarness.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Balance;

using System.Globalization;
using System.IO;
using System.Text;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The offline measurement bench of the PVE balance work (WP5 of <c>docs/pve-balance/PLAN.md</c>).
/// </summary>
/// <remarks>
/// <para>
/// It sweeps class × archetype × skill × refinement level and reports, for each combination, the hit chance, the
/// average damage per hit, the average damage per attempt and how many attempts it takes to kill the reference
/// monster. Every number comes out of <see cref="AttackableExtensions.CalculateDamageAsync"/> itself, against a
/// real <see cref="MUnique.OpenMU.GameLogic.NPC.Monster"/> built from the real configuration - there is no second
/// implementation of the formula here to drift out of sync.
/// </para>
/// <para>
/// It is marked explicit because it is a measuring tool, not an assertion: it takes minutes and it has no notion
/// of a correct answer. Run it with:
/// <c>dotnet test --filter FullyQualifiedName~PveBalanceHarness</c>.
/// </para>
/// </remarks>
[TestFixture]
[Explicit("Measurement tool for the PVE balance work, not an assertion. Takes several minutes.")]
public class PveBalanceHarness
{
    /// <summary>
    /// How many attacks are rolled per combination. The damage roll, the critical and excellent chances and the
    /// hit chance are all random and cannot be seeded, so the sweep averages them out instead.
    /// </summary>
    private const int Iterations = 20000;

    /// <summary>
    /// The anti-cheat minimum interval between two attacks, mirrored from
    /// <c>SpeedHackDetectConfiguration</c>. It is a ceiling on the attack rate, not the rate itself.
    /// </summary>
    private const double SpeedHackMinIntervalMs = 60.0;

    /// <summary>
    /// The base delay the attack speed is subtracted from, mirrored from <c>SpeedHackDetectConfiguration</c>.
    /// </summary>
    private const double SpeedHackBaseDelayMs = 450.0;

    /// <summary>
    /// How many milliseconds one point of attack speed shaves off the minimum interval, mirrored from
    /// <c>SpeedHackDetectConfiguration</c>.
    /// </summary>
    private const double SpeedHackScalingFactor = 1.2;

    private PveBalanceWorld _world = null!;

    /// <summary>
    /// Builds the world once for the whole sweep.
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
    /// Runs the sweep and writes the report.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task MeasureAsync()
    {
        var monster = await this._world.CreateReferenceMonsterAsync(BalanceRules.ReferenceMonster).ConfigureAwait(false);
        var monsterHealth = monster.Attributes[Stats.MaximumHealth];
        var results = new List<MeasurementRow>();
        var speeds = new List<SpeedRow>();

        foreach (var build in BalanceBuilds.All)
        {
            var skills = this._world.GetAttackSkills(build.ClassName).ToList();
            foreach (var itemLevel in BalanceRules.RefinementLevels)
            {
                var player = await this._world.CreatePlayerAsync(build, itemLevel).ConfigureAwait(false);
                var overrated = monster.Attributes[Stats.DefenseRatePvm] > player.Attributes![Stats.AttackRatePvm];
                if (itemLevel == BalanceRules.RefinementLevels[0])
                {
                    speeds.Add(new SpeedRow(
                        build,
                        player.Attributes[Stats.AttackSpeed],
                        player.Attributes[Stats.MagicSpeed],
                        player.Attributes[Stats.AttackRatePvm]));
                }

                foreach (var skill in skills)
                {
                    var skillEntry = player.SkillList!.GetSkill((ushort)skill.Number);
                    if (skillEntry is null)
                    {
                        continue;
                    }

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

                    // A skill declares how many hits one use produces. Killing Blow lands four times for one
                    // key press, so comparing it hit against a single-hit skill understates it fourfold.
                    var hitsPerUse = Math.Max((short)1, skill.NumberOfHitsPerAttack);
                    results.Add(new MeasurementRow(
                        build,
                        skill,
                        itemLevel,
                        (double)hits / Iterations,
                        hits > 0 ? (double)totalDamage / hits : 0,
                        (double)totalDamage / Iterations,
                        (double)totalDamage / Iterations * hitsPerUse,
                        overrated));
                }

                await player.DisconnectAsync().ConfigureAwait(false);
            }

            TestContext.Progress.WriteLine($"{build.Name}: done.");
        }

        var report = BuildReport(results, speeds, monsterHealth);
        var path = GetReportPath();
        await File.WriteAllTextAsync(path, report, Encoding.UTF8).ConfigureAwait(false);
        TestContext.Progress.WriteLine($"Report written to {path}");
    }

    /// <summary>
    /// Gets where the report goes: the balance documentation folder when the harness runs from inside the repo,
    /// so that re-running it updates the document the plan asks for, and the test's own work directory otherwise.
    /// </summary>
    private static string GetReportPath()
    {
        const string reportName = "05-mediciones-offline.md";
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

    private static string BuildReport(IReadOnlyList<MeasurementRow> rows, IReadOnlyList<SpeedRow> speeds, float monsterHealth)
    {
        var culture = CultureInfo.InvariantCulture;
        var report = new StringBuilder();
        report.AppendLine("# 05 — Mediciones offline del daño PVE");
        report.AppendLine();
        report.AppendLine("> Cierra el **WP5** de `PLAN.md`. Generado por");
        report.AppendLine("> `OpenMU/tests/MUnique.OpenMU.Tests/Balance/PveBalanceHarness.cs`. **No editar a mano: regenerar** con");
        report.AppendLine("> `dotnet test OpenMU/tests/MUnique.OpenMU.Tests --filter FullyQualifiedName~PveBalanceHarness`.");
        report.AppendLine();
        report.AppendLine("## Qué mide y qué no");
        report.AppendLine();
        report.AppendLine("Cada número sale de `AttackableExtensions.CalculateDamageAsync` — el mismo pipeline que corre el");
        report.AppendLine("servidor — contra un monstruo real construido desde la configuración real. No hay una segunda");
        report.AppendLine("implementación de la fórmula acá que se pueda desincronizar.");
        report.AppendLine();
        report.AppendLine("- **Mide** daño por golpe, daño por uso de la skill, porcentaje de acierto y usos necesarios para matar.");
        report.AppendLine("- **No mide tiempo de muerte**: el ritmo de ataque lo marca la animación del cliente, no el servidor.");
        report.AppendLine("  Eso es el WP6, con el cliente real. Una skill que pega la mitad pero al doble de velocidad empata,");
        report.AppendLine("  y acá se lee como la mitad.");
        report.AppendLine("- **No mide el valor del área**: contra un solo monstruo, una skill de área rinde por un objetivo. En");
        report.AppendLine("  farmeo real rinde por todos los que alcanza, que es justo para lo que existe.");
        report.AppendLine("- **Fuera de alcance** (según `00-reglas.md`): armadura, alas, pets, excellent, ancient y el árbol de");
        report.AppendLine("  maestro. Las skills de maestro quedan excluidas del barrido por eso mismo.");
        report.AppendLine();
        report.AppendLine(culture, $"Condiciones: nivel {BalanceRules.Level}, {BalanceRules.Resets} resets, presupuesto de {BalanceRules.StatPointBudget:N0} puntos igual para");
        report.AppendLine(culture, $"todas las clases, arma T5 común. Monstruo de referencia: **{BalanceRules.ReferenceMonster}** ({monsterHealth:N0} de vida,");
        report.AppendLine(culture, $"215 de defensa). {Iterations:N0} ataques por combinación — el daño, el crítico y el acierto son aleatorios y no se");
        report.AppendLine("pueden sembrar, así que se promedian.");
        report.AppendLine();
        report.AppendLine("> ⚠️ **Los arquetipos son provisionales.** `01-builds.md` y `02-matriz-skills.md` se perdieron antes de");
        report.AppendLine("> commitearse, así que el reparto de puntos y la elección de skill principal de cada clase todavía no son");
        report.AppendLine("> decisiones tomadas. Cada arquetipo de acá se apoya en una ruta de escalado que sí existe en los");
        report.AppendLine("> `Class*.cs`, pero cuáles son oficialmente viables es el WP1. Se editan en `BalanceBuilds.cs`.");
        report.AppendLine();
        report.AppendLine("## Roster medido");
        report.AppendLine();
        report.AppendLine("| Clase | Arquetipo | Arma | Fue | Agi | Vit | Ene | Com |");
        report.AppendLine("|---|---|---|---|---|---|---|---|");
        foreach (var build in BalanceBuilds.All)
        {
            var leadership = build.PointsIn(Stats.BaseLeadership);
            report.AppendLine(culture, $"| {build.ClassName} | {build.ArchetypeName} | {build.WeaponName}{(build.AmmunitionName is { } ammo ? $" + {ammo}" : string.Empty)} | {build.PointsIn(Stats.BaseStrength):N0} | {build.PointsIn(Stats.BaseAgility):N0} | {build.PointsIn(Stats.BaseVitality):N0} | {build.PointsIn(Stats.BaseEnergy):N0} | {(leadership > 0 ? leadership.ToString("N0", culture) : "—")} |");
        }

        report.AppendLine();
        report.AppendLine(culture, $"Piso fijo antes del reparto: {BalanceRules.SurvivalFloor[Stats.BaseVitality]:N0} de Vitalidad y {BalanceRules.SurvivalFloor[Stats.BaseAgility]:N0} de Agilidad para sobrevivir, más");
        report.AppendLine(culture, $"{BalanceRules.SurvivalFloor[Stats.BaseStrength]:N0} de Fuerza, que no es una decisión de diseño sino el requisito de las armas T5.");
        report.AppendLine();

        // The comparison between classes: each build with the skill that hits hardest for it, at each refinement
        // level. Which skill *should* be the reference one is WP2's call; the hardest hitting one is the honest
        // stand-in while that document does not exist.
        report.AppendLine("## Comparación entre clases — mejor skill de cada arquetipo");
        report.AppendLine();
        foreach (var itemLevel in BalanceRules.RefinementLevels)
        {
            var atLevel = rows.Where(r => r.ItemLevel == itemLevel)
                .GroupBy(r => r.Build)
                .Select(g => g.MaxBy(r => r.DamagePerUse)!)
                .OrderByDescending(r => r.DamagePerUse)
                .ToList();
            if (atLevel.Count == 0)
            {
                continue;
            }

            var median = Median(atLevel.Select(r => r.DamagePerUse).ToList());
            report.AppendLine(culture, $"### Arma +{itemLevel}");
            report.AppendLine();
            report.AppendLine("| Clase | Arquetipo | Skill | Impactos | Acierto | Daño/golpe | Daño/uso | Usos para matar | Δ mediana |");
            report.AppendLine("|---|---|---|---|---|---|---|---|---|");
            foreach (var row in atLevel)
            {
                var deviation = median > 0 ? (row.DamagePerUse / median) - 1 : 0;
                var usesToKill = row.DamagePerUse > 0 ? monsterHealth / row.DamagePerUse : double.PositiveInfinity;
                var hits = Math.Max((short)1, row.Skill.NumberOfHitsPerAttack);
                report.AppendLine(culture, $"| {row.Build.ClassName} | {row.Build.ArchetypeName} | {row.Skill.Name} | {hits} | {row.HitChance:P1} | {row.DamagePerHit:N0} | {row.DamagePerUse:N0} | {usesToKill:N1} | {deviation:+0.0 %;-0.0 %;0.0 %}{(row.Overrated ? " ⚠️" : string.Empty)} |");
            }

            report.AppendLine();
            report.AppendLine(culture, $"Mediana: {median:N0} de daño por uso. Dispersión: {Spread(atLevel.Select(r => r.DamagePerUse).ToList()):P1}.");
            report.AppendLine();
        }

        // Everything above is damage per hit. What turns that into a time to kill is how often a character can
        // attack, and that is not the same number for every class - the divisor from agility to attack speed
        // ranges from Agi/9 to Agi/50 depending on the class.
        report.AppendLine("## Velocidad de ataque");
        report.AppendLine();
        report.AppendLine("El servidor **no marca el ritmo**: lo marca la animación del cliente. Lo único que impone el");
        report.AppendLine(culture, $"servidor es un intervalo mínimo de `max({SpeedHackMinIntervalMs:N0}; {SpeedHackBaseDelayMs:N0} − velocidad × {SpeedHackScalingFactor})` ms");
        report.AppendLine("([SpeedHackDetectConfiguration.cs](../../OpenMU/src/GameLogic/PlugIns/SpeedHackDetectConfiguration.cs)),");
        report.AppendLine("o sea un **techo**, no el ritmo real. La columna de golpes por segundo de acá es ese techo:");
        report.AppendLine("sirve para ver quién está limitado por el servidor y quién por su animación, no para predecir el");
        report.AppendLine("tiempo de muerte. Eso es el WP6.");
        report.AppendLine();
        report.AppendLine("| Clase | Arquetipo | Vel. ataque | Vel. magia | Techo golpes/s | Tasa de ataque |");
        report.AppendLine("|---|---|---|---|---|---|");
        foreach (var speed in speeds)
        {
            var interval = Math.Max(SpeedHackMinIntervalMs, SpeedHackBaseDelayMs - (speed.AttackSpeed * SpeedHackScalingFactor));
            var magicInterval = Math.Max(SpeedHackMinIntervalMs, SpeedHackBaseDelayMs - (speed.MagicSpeed * SpeedHackScalingFactor));
            var best = Math.Min(interval, magicInterval);
            report.AppendLine(culture, $"| {speed.Build.ClassName} | {speed.Build.ArchetypeName} | {speed.AttackSpeed:N0} | {speed.MagicSpeed:N0} | {1000 / best:N1} | {speed.AttackRatePvm:N0} |");
        }

        report.AppendLine();
        report.AppendLine("## Detalle — toda skill de toda build");
        report.AppendLine();
        report.AppendLine("`Alcance` es la distancia máxima en casillas y `Golpes` cuántos impactos declara la skill por uso.");
        report.AppendLine("Una skill de área pega a varios objetivos a la vez: contra un solo monstruo su daño se lee bajo,");
        report.AppendLine("contra un grupo es lo contrario.");
        report.AppendLine();
        report.AppendLine("| Clase | Arquetipo | Skill | Tipo | Alcance | Área | Impactos | +Ref | Acierto | Daño/golpe | Daño/uso | Usos para matar |");
        report.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var row in rows.OrderBy(r => r.Build.ClassName).ThenBy(r => r.Build.ArchetypeName).ThenBy(r => r.Skill.Number).ThenBy(r => r.ItemLevel))
        {
            var usesToKill = row.DamagePerUse > 0 ? monsterHealth / row.DamagePerUse : double.PositiveInfinity;
            var isArea = row.Skill.SkillType is SkillType.AreaSkillAutomaticHits or SkillType.AreaSkillExplicitHits or SkillType.AreaSkillExplicitTarget;
            var hits = Math.Max((short)1, row.Skill.NumberOfHitsPerAttack);
            report.AppendLine(culture, $"| {row.Build.ClassName} | {row.Build.ArchetypeName} | {row.Skill.Name} | {row.Skill.DamageType} | {row.Skill.Range} | {(isArea ? "sí" : "no")} | {hits} | +{row.ItemLevel} | {row.HitChance:P1} | {row.DamagePerHit:N0} | {row.DamagePerUse:N0} | {usesToKill:N1} |");
        }

        var overrated = rows.Where(r => r.Overrated).Select(r => r.Build.Name).Distinct().ToList();
        report.AppendLine();
        report.AppendLine("## Acantilado `Overrates`");
        report.AppendLine();
        report.AppendLine(overrated.Count == 0
            ? "Ninguna build cae en la penalización ×0,3 por tasa de ataque insuficiente."
            : $"⚠️ Caen en la penalización ×0,3: {string.Join(", ", overrated)}. Es un problema de puntería, no de daño.");

        return report.ToString();
    }

    private static double Median(IReadOnlyList<double> values)
    {
        var sorted = values.OrderBy(v => v).ToList();
        if (sorted.Count == 0)
        {
            return 0;
        }

        return sorted.Count % 2 == 1
            ? sorted[sorted.Count / 2]
            : (sorted[(sorted.Count / 2) - 1] + sorted[sorted.Count / 2]) / 2;
    }

    private static double Spread(IReadOnlyList<double> values)
    {
        if (values.Count == 0)
        {
            return 0;
        }

        var min = values.Min();
        return min > 0 ? (values.Max() / min) - 1 : double.PositiveInfinity;
    }

    /// <summary>
    /// One measured combination.
    /// </summary>
    /// <param name="Build">The build under test.</param>
    /// <param name="Skill">The skill it attacked with.</param>
    /// <param name="ItemLevel">The refinement level of its weapon.</param>
    /// <param name="HitChance">The share of attacks which landed.</param>
    /// <param name="DamagePerHit">The average damage of a landed attack.</param>
    /// <param name="DamagePerAttempt">The average damage of one hit, misses included.</param>
    /// <param name="DamagePerUse">The average damage of one use of the skill: the damage per attempt times the
    /// hits the skill declares per use. This is the number to compare classes with - it is what one key press is
    /// worth, and it still leaves out how often that key press can be pressed, which only WP6 can measure.</param>
    /// <param name="Overrated">Whether the monster's defense rate beats the attacker's attack rate, which costs
    /// 70 % of the damage. It is a precision problem, and pulling the damage lever would be the wrong fix.</param>
    private sealed record MeasurementRow(
        BalanceBuild Build,
        Skill Skill,
        byte ItemLevel,
        double HitChance,
        double DamagePerHit,
        double DamagePerAttempt,
        double DamagePerUse,
        bool Overrated);

    /// <summary>
    /// The speed attributes of one build, which are what decides how often the measured damage lands.
    /// </summary>
    /// <param name="Build">The build.</param>
    /// <param name="AttackSpeed">The attack speed, which the physical classes attack with.</param>
    /// <param name="MagicSpeed">The magic speed, which the casting classes attack with.</param>
    /// <param name="AttackRatePvm">The attack rate, which decides the hit chance.</param>
    private sealed record SpeedRow(
        BalanceBuild Build,
        float AttackSpeed,
        float MagicSpeed,
        float AttackRatePvm);
}
