// <copyright file="PveAreaSkillHarness.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Balance;

using System.Globalization;
using System.IO;
using System.Text;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Skills;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Measures what <see cref="PveBalanceHarness"/> cannot: the skills whose damage per use does not come from
/// one call to the damage function.
/// </summary>
/// <remarks>
/// <para>
/// The other harness calls <c>CalculateDamageAsync</c> directly, which answers "how much is one hit worth".
/// For an area skill that is only part of the answer: <see cref="AreaSkillAttackAction"/> decides how many
/// hits actually land, and it takes the distance, the direction and the skill's own settings into account.
/// Evil Spirit, for one, lands with a chance of <c>0.7 ^ distance</c> after its first hit; Earthshake
/// declares between nine and fifteen hits per use.
/// </para>
/// <para>
/// So this harness runs the **real action** - the same one the client's packet handler runs - and counts the
/// hits through <see cref="HitRecorder"/>, which listens on the same view plug-in the client listens on.
/// Run it with <c>dotnet test --filter FullyQualifiedName~PveAreaSkillHarness</c>.
/// </para>
/// </remarks>
[TestFixture]
[Explicit("Measurement tool for the PVE balance work, not an assertion.")]
public class PveAreaSkillHarness
{
    /// <summary>
    /// How many times each skill is used per combination. Far lower than the damage sweep's count: every
    /// use goes through the whole action, and the skills with deferred hits schedule real delays.
    /// </summary>
    private const int Uses = 60;

    /// <summary>
    /// How many uses are fired before waiting for their deferred hits to land.
    /// </summary>
    /// <remarks>
    /// This is not a performance knob, it is a correctness one. The skills with deferred hits schedule each
    /// hit on its own background task, and the attribute system those tasks write to is not thread safe -
    /// the bot code warns that a lost race corrupts a character's attribute graph for good. Firing all the
    /// uses back to back left hundreds of tasks in flight at once and did exactly that: the elf's first
    /// measurement was fine and every one after it read zero hits.
    /// </remarks>
    private const int BatchSize = 10;

    /// <summary>
    /// The refinement level the area sweep runs at. One level is enough - what is being measured here is
    /// the count of hits, which the weapon does not change.
    /// </summary>
    private const byte ItemLevel = 13;

    /// <summary>
    /// The distances the skills are measured at, in tiles. Skills out of range at a distance are skipped.
    /// </summary>
    private static readonly int[] Distances = { 1, 3, 5, 7 };

    /// <summary>
    /// How long to wait after the last use before reading the counters, so that the deferred hits which
    /// were scheduled on background tasks have landed. The slowest settings in the game are a second
    /// between hits with two hits per target, plus the travel delay.
    /// </summary>
    private static readonly TimeSpan SettleTime = TimeSpan.FromSeconds(4);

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
    /// Runs the area sweep and writes the report.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task MeasureAreaSkillsAsync()
    {
        var action = new AreaSkillAttackAction();
        var results = new List<AreaRow>();

        foreach (var build in BalanceBuilds.All)
        {
            var areaSkills = this._world.GetAttackSkills(build.ClassName)
                .Where(IsAreaSkill)
                .ToList();
            if (areaSkills.Count == 0)
            {
                continue;
            }

            var recorder = new HitRecorder();
            var player = await this._world.CreatePlayerAsync(build, ItemLevel, recorder).ConfigureAwait(false);

            foreach (var skill in areaSkills)
            {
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

                    var row = await MeasureAsync(action, player, monster, skill, recorder, distance).ConfigureAwait(false);
                    results.Add(row with { Build = build });
                    await monster.DisposeAsync().ConfigureAwait(false);
                }
            }

            await player.DisconnectAsync().ConfigureAwait(false);
            TestContext.Progress.WriteLine($"{build.Name}: {areaSkills.Count} area skills done.");
        }

        var report = BuildReport(results);
        var path = GetReportPath();
        await File.WriteAllTextAsync(path, report, Encoding.UTF8).ConfigureAwait(false);
        TestContext.Progress.WriteLine($"Report written to {path}");
    }

    private static bool IsAreaSkill(Skill skill)
    {
        return skill.SkillType is SkillType.AreaSkillAutomaticHits or SkillType.AreaSkillExplicitHits or SkillType.AreaSkillExplicitTarget;
    }

    private static async ValueTask<AreaRow> MeasureAsync(
        AreaSkillAttackAction action,
        Player player,
        Monster monster,
        Skill skill,
        HitRecorder recorder,
        int distance)
    {
        // A monster which dies stops being a target, and the sweep would silently measure fewer and fewer
        // hits. Giving it an enormous pool keeps it standing for the whole run without touching the
        // defense, which is what the damage actually depends on.
        monster.Attributes[Stats.MaximumHealth] = float.MaxValue / 4;
        monster.Attributes[Stats.CurrentHealth] = float.MaxValue / 4;

        var rotation = (byte)(player.Position.GetAngleDegreeTo(monster.Position) / 360.0 * 255.0);
        recorder.Reset();

        for (var i = 0; i < Uses; i++)
        {
            // The skill costs mana and ability; without a refill the run would stop after a handful of
            // uses and the average would be taken over whatever landed before that.
            player.Attributes![Stats.CurrentMana] = player.Attributes[Stats.MaximumMana];
            player.Attributes[Stats.CurrentAbility] = player.Attributes[Stats.MaximumAbility];

            // And the bow eats an arrow per hit. Leaving that alone made the elf read zero on every skill
            // measured after her quiver ran dry - a quiver holds 255 arrows and this loop fires hundreds.
            if (player.Inventory?.EquippedAmmunitionItem is { } ammunition)
            {
                ammunition.Durability = ammunition.Definition!.Durability;
                player.Attributes[Stats.AmmunitionAmount] = ammunition.Definition.Durability;
            }

            await action.AttackAsync(player, monster.Id, (ushort)skill.Number, monster.Position, rotation, true).ConfigureAwait(false);

            // Let each batch's deferred hits land before starting the next one, so that only a handful of
            // background tasks ever touch the attribute system at the same time.
            if ((i + 1) % BatchSize == 0)
            {
                await Task.Delay(SettleTime).ConfigureAwait(false);
            }
        }

        await Task.Delay(SettleTime).ConfigureAwait(false);

        return new AreaRow(
            null!,
            skill,
            distance,
            (double)recorder.Hits / Uses,
            recorder.Hits > 0 ? (double)recorder.Damage / recorder.Hits : 0,
            (double)recorder.Damage / Uses);
    }

    private static string GetReportPath()
    {
        const string reportName = "07-mediciones-area.md";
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

    private static string BuildReport(IReadOnlyList<AreaRow> rows)
    {
        var culture = CultureInfo.InvariantCulture;
        var report = new StringBuilder();
        report.AppendLine("# 07 — Skills de área: impactos reales por uso y por distancia");
        report.AppendLine();
        report.AppendLine("> Generado por `OpenMU/tests/MUnique.OpenMU.Tests/Balance/PveAreaSkillHarness.cs`.");
        report.AppendLine("> **No editar a mano: regenerar** con");
        report.AppendLine("> `dotnet test OpenMU/tests/MUnique.OpenMU.Tests --filter FullyQualifiedName~PveAreaSkillHarness`.");
        report.AppendLine();
        report.AppendLine("A diferencia de [`05-mediciones-offline.md`](05-mediciones-offline.md), que llama a la función de");
        report.AppendLine("daño directamente, acá se ejecuta la **acción real** `AreaSkillAttackAction` — la misma que corre");
        report.AppendLine("cuando llega el paquete de un cliente — y se cuentan los impactos escuchando el mismo aviso que");
        report.AppendLine("recibe el cliente. Por eso esta tabla sí ve el cono de dirección, el acierto que cae con la");
        report.AppendLine("distancia y los impactos mínimos y máximos de cada skill.");
        report.AppendLine();
        report.AppendLine(culture, $"Condiciones: arma +{ItemLevel}, {Uses} usos por combinación, un solo monstruo de referencia");
        report.AppendLine("(**contra un objetivo**: el valor de área con varios monstruos es otra medición).");
        report.AppendLine();
        report.AppendLine("**Impactos/uso menor que 1** significa que la skill falla: o el objetivo queda fuera del cono, o el");
        report.AppendLine("acierto cayó con la distancia. **Mayor que 1** significa que pega varias veces al mismo objetivo.");
        report.AppendLine();
        report.AppendLine("| Clase | Arquetipo | Skill | Alcance | Distancia | Impactos/uso | Daño/golpe | Daño/uso |");
        report.AppendLine("|---|---|---|---|---|---|---|---|");
        foreach (var row in rows.OrderBy(r => r.Build.ClassName).ThenBy(r => r.Build.ArchetypeName).ThenBy(r => r.Skill.Number).ThenBy(r => r.Distance))
        {
            report.AppendLine(culture, $"| {row.Build.ClassName} | {row.Build.ArchetypeName} | {row.Skill.Name} | {row.Skill.Range} | {row.Distance} | {row.HitsPerUse:N2} | {row.DamagePerHit:N0} | {row.DamagePerUse:N0} |");
        }

        report.AppendLine();
        report.AppendLine("## Skills cuyo rendimiento cambia con la distancia");
        report.AppendLine();
        report.AppendLine("| Clase | Arquetipo | Skill | Daño/uso cerca | Daño/uso lejos | Caída |");
        report.AppendLine("|---|---|---|---|---|---|");
        foreach (var group in rows.GroupBy(r => (r.Build.Name, r.Skill.Number)))
        {
            var ordered = group.OrderBy(r => r.Distance).ToList();
            if (ordered.Count < 2)
            {
                continue;
            }

            var near = ordered.First();
            var far = ordered.Last();
            if (near.DamagePerUse <= 0)
            {
                continue;
            }

            var drop = 1 - (far.DamagePerUse / near.DamagePerUse);
            if (Math.Abs(drop) < 0.05)
            {
                continue;
            }

            report.AppendLine(culture, $"| {near.Build.ClassName} | {near.Build.ArchetypeName} | {near.Skill.Name} | {near.DamagePerUse:N0} (dist {near.Distance}) | {far.DamagePerUse:N0} (dist {far.Distance}) | {drop:P0} |");
        }

        return report.ToString();
    }

    /// <summary>
    /// One measured combination of build, skill and distance.
    /// </summary>
    /// <param name="Build">The build.</param>
    /// <param name="Skill">The skill.</param>
    /// <param name="Distance">The distance to the monster, in tiles.</param>
    /// <param name="HitsPerUse">How many hits one use of the skill landed on the single target.</param>
    /// <param name="DamagePerHit">The average damage of one landed hit.</param>
    /// <param name="DamagePerUse">The average damage one use of the skill did to the target.</param>
    private sealed record AreaRow(
        BalanceBuild Build,
        Skill Skill,
        int Distance,
        double HitsPerUse,
        double DamagePerHit,
        double DamagePerUse);
}
