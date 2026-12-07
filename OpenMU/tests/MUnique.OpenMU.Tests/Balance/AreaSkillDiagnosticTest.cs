// <copyright file="AreaSkillDiagnosticTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Balance;

using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlayerActions.Skills;

/// <summary>
/// A throwaway diagnostic for the archer elf reading zero hits on every skill after the first one in
/// <see cref="PveAreaSkillHarness"/>. It prints the state the skill action gates on, so that the reason is
/// read off the game rather than guessed at.
/// </summary>
[TestFixture]
[Explicit("Diagnostic, not an assertion.")]
public class AreaSkillDiagnosticTest
{
    /// <summary>
    /// Fires the archer's skills one after another and prints what the gates say each time.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task WhyDoesTheArcherReadZeroAsync()
    {
        using var world = await PveBalanceWorld.CreateAsync().ConfigureAwait(false);
        var build = BalanceBuilds.All.First(b => b is { ClassName: "High Elf", ArchetypeName: "arqueria" });
        var recorder = new HitRecorder();
        var player = await world.CreatePlayerAsync(build, 13, recorder).ConfigureAwait(false);
        var action = new AreaSkillAttackAction();

        foreach (var skill in world.GetAttackSkills(build.ClassName))
        {
            foreach (var distance in new[] { 1, 3, 5 })
            {
                if (distance > skill.Range)
                {
                    continue;
                }

                var monster = await world.CreateMonsterAtDistanceAsync(BalanceRules.ReferenceMonster, distance).ConfigureAwait(false);
                if (monster is null)
                {
                    TestContext.Progress.WriteLine($"{skill.Name} d{distance}: no spot for the monster.");
                    continue;
                }

                monster.Attributes[Stats.MaximumHealth] = float.MaxValue / 4;
                monster.Attributes[Stats.CurrentHealth] = float.MaxValue / 4;

                player.Attributes![Stats.CurrentMana] = player.Attributes[Stats.MaximumMana];
                player.Attributes[Stats.CurrentAbility] = player.Attributes[Stats.MaximumAbility];

                var consumeOk = player.SkillList!.GetSkill((ushort)skill.Number) is { } skillEntry
                    && await player.TryConsumeForSkillAsync(skillEntry).ConfigureAwait(false);
                var realDistance = player.GetDistanceTo(monster);
                var rotation = (byte)(player.Position.GetAngleDegreeTo(monster.Position) / 360.0 * 255.0);

                recorder.Reset();
                for (var i = 0; i < 20; i++)
                {
                    player.Attributes[Stats.CurrentMana] = player.Attributes[Stats.MaximumMana];
                    player.Attributes[Stats.CurrentAbility] = player.Attributes[Stats.MaximumAbility];
                    await action.AttackAsync(player, monster.Id, (ushort)skill.Number, monster.Position, rotation, true).ConfigureAwait(false);
                }

                await Task.Delay(2000).ConfigureAwait(false);

                TestContext.Progress.WriteLine(
                    $"{skill.Name,-14} d{distance} | hits={recorder.Hits,4} | consume={consumeOk} | weapons={player.Attributes[Stats.EquippedWeaponCount]} " +
                    $"| ammo={player.Attributes[Stats.AmmunitionAmount],6:N0} | mana={player.Attributes[Stats.CurrentMana]:N0}/{player.Attributes[Stats.MaximumMana]:N0} " +
                    $"| ag={player.Attributes[Stats.CurrentAbility]:N0}/{player.Attributes[Stats.MaximumAbility]:N0} " +
                    $"| realDist={realDistance} | playerPos={player.Position} monsterPos={monster.Position} | alive={monster.IsAlive} | onMap={monster.CurrentMap is not null}");

                await monster.DisposeAsync().ConfigureAwait(false);
            }
        }

        await player.DisconnectAsync().ConfigureAwait(false);
    }
}
