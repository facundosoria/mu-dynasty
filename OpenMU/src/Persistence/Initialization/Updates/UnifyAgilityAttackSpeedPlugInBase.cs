// <copyright file="UnifyAgilityAttackSpeedPlugInBase.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// This update makes agility contribute to attack speed the same way for every character class, so that the
/// server-enforced character-stat limit of 65,000 (see MuMain/docs/character-stats.md) yields an attack speed
/// of exactly 500 from agility alone, no matter which class reaches it.
/// </summary>
public abstract class UnifyAgilityAttackSpeedPlugInBase : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Unify Agility to Attack Speed Scaling";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Makes agility contribute to attack speed the same way for every class, capped at 500 at the maximum agility stat.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 08, 20, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        const float agilityToAttackSpeedFactor = 500f / 65000f;

        foreach (var characterClass in gameConfiguration.CharacterClasses)
        {
            if (characterClass.AttributeCombinations.FirstOrDefault(
                    rel => rel.TargetAttribute == Stats.AttackSpeed && rel.InputAttribute == Stats.TotalAgility) is { } agilityToAttackSpeed)
            {
                agilityToAttackSpeed.InputOperand = agilityToAttackSpeedFactor;
            }
        }
    }
}
