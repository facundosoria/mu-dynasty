// <copyright file="UnifyAgilityDefenseScalingPlugInBase.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// This update makes agility contribute to armor (<see cref="Stats.DefenseBase"/>), PvE defense rate
/// (<see cref="Stats.DefenseRatePvm"/>) and PvP defense rate (<see cref="Stats.DefenseRatePvp"/>) the same way
/// for every character class, and does the same for level's contribution to PvP defense rate. Every class is
/// raised to the highest factor any class already had (Dark Knight's, except the level factor which every
/// class but Rage Fighter already had), so nobody loses defense and the classes that scaled worse catch up.
/// </summary>
public abstract class UnifyAgilityDefenseScalingPlugInBase : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Unify Agility to Defense Scaling";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Makes agility and level contribute to armor and PvE/PvP defense rate the same way for every class.";

    /// <summary>
    /// The factor applied to <see cref="Stats.TotalAgility"/> to get its contribution to <see cref="Stats.DefenseBase"/>
    /// (armor) and <see cref="Stats.DefenseRatePvm"/> (PvE defense rate).
    /// </summary>
    private const float AgilityToDefenseFactor = 1.0f / 3;

    /// <summary>
    /// The factor applied to <see cref="Stats.TotalAgility"/> to get its contribution to <see cref="Stats.DefenseRatePvp"/>.
    /// </summary>
    private const float AgilityToDefenseRatePvpFactor = 0.5f;

    /// <summary>
    /// The factor applied to <see cref="Stats.TotalLevel"/> to get its contribution to <see cref="Stats.DefenseRatePvp"/>.
    /// </summary>
    private const float LevelToDefenseRatePvpFactor = 2f;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 08, 20, 13, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var characterClass in gameConfiguration.CharacterClasses)
        {
            // DefenseBase is fed directly by agility for most classes, and through an intermediate "stats
            // defense" attribute for the summoner. Either way, the relationship whose input is agility (or the
            // intermediate attribute solely fed by agility) is what needs the unified factor.
            if (characterClass.AttributeCombinations.FirstOrDefault(
                    rel => rel.TargetAttribute == Stats.DefenseBase && rel.InputAttribute == Stats.TotalAgility) is { } agilityToDefenseBase)
            {
                agilityToDefenseBase.InputOperand = AgilityToDefenseFactor;
            }
            else if (characterClass.AttributeCombinations.FirstOrDefault(rel => rel.TargetAttribute == Stats.DefenseBase)?.InputAttribute is { } statsDefense
                     && characterClass.AttributeCombinations.FirstOrDefault(
                         rel => rel.TargetAttribute == statsDefense && rel.InputAttribute == Stats.TotalAgility) is { } agilityToStatsDefense)
            {
                agilityToStatsDefense.InputOperand = AgilityToDefenseFactor;
            }

            if (characterClass.AttributeCombinations.FirstOrDefault(
                    rel => rel.TargetAttribute == Stats.DefenseRatePvm && rel.InputAttribute == Stats.TotalAgility) is { } agilityToDefenseRatePvm)
            {
                agilityToDefenseRatePvm.InputOperand = AgilityToDefenseFactor;
            }

            if (characterClass.AttributeCombinations.FirstOrDefault(
                    rel => rel.TargetAttribute == Stats.DefenseRatePvp && rel.InputAttribute == Stats.TotalAgility) is { } agilityToDefenseRatePvp)
            {
                agilityToDefenseRatePvp.InputOperand = AgilityToDefenseRatePvpFactor;
            }

            if (characterClass.AttributeCombinations.FirstOrDefault(
                    rel => rel.TargetAttribute == Stats.DefenseRatePvp && rel.InputAttribute == Stats.TotalLevel) is { } levelToDefenseRatePvp)
            {
                levelToDefenseRatePvp.InputOperand = LevelToDefenseRatePvpFactor;
            }
        }
    }
}
