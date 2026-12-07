// <copyright file="AddSkillCooldownsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Fills the newly added <see cref="Skill.CooldownSeconds"/> for the skills which are supposed to have a cooldown.
/// </summary>
/// <remarks>
/// The skill creation always took a cooldown, but in minutes and without ever writing it anywhere, so the values
/// below never had an effect. They are kept as they were, just expressed in seconds now.
/// <para>
/// Ice Arrow is the first skill which gets a cooldown for balancing reasons: it's the High Elf's control skill,
/// and a control skill without a cooldown is a permanent lock rather than a window of opportunity.
/// </para>
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("006e0730-98f2-4f33-9662-3bc171742fbb")]
public class AddSkillCooldownsUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Add skill cooldowns";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Adds the cooldown in seconds to the skills which are supposed to have one, so that they can't be used again right away. Also gives Ice Arrow a cooldown of 8 seconds.";

    /// <summary>
    /// The cooldown in seconds, by skill number.
    /// </summary>
    private static readonly (SkillNumber Skill, int CooldownSeconds)[] Cooldowns =
    {
        (SkillNumber.IceArrow, 8),
        (SkillNumber.CancelStun, 120),
        (SkillNumber.CancelInvisibility, 120),
        (SkillNumber.Stun, 240),
        (SkillNumber.SwellMana, 240),
        (SkillNumber.Invisibility, 300),
        (SkillNumber.SpellofProtection, 300),
        (SkillNumber.SpellofRestriction, 300),
        (SkillNumber.ShieldBurn, 300),
        (SkillNumber.AbolishMagic, 480),
        (SkillNumber.SpellofPursuit, 600),
    };

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 08, 17, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var (skillNumber, cooldownSeconds) in Cooldowns)
        {
            if (gameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)skillNumber) is { } skill)
            {
                skill.CooldownSeconds = cooldownSeconds;
            }
        }

        // A master skill which replaces a regular one takes its place in the skill list, so it has to carry the
        // cooldown as well. Otherwise learning the strengthener would be a way to get rid of the cooldown.
        foreach (var masterSkill in gameConfiguration.Skills.Where(s => s.MasterDefinition?.ReplacedSkill is not null))
        {
            var replacedSkill = masterSkill.MasterDefinition!.ReplacedSkill!;
            while (replacedSkill.MasterDefinition?.ReplacedSkill is { } furtherReplacedSkill)
            {
                replacedSkill = furtherReplacedSkill;
            }

            masterSkill.CooldownSeconds = replacedSkill.CooldownSeconds;
        }

        return ValueTask.CompletedTask;
    }
}
