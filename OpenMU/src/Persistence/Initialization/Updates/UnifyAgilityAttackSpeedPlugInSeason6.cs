// <copyright file="UnifyAgilityAttackSpeedPlugInSeason6.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// This update makes agility contribute to attack speed the same way for every character class, on the Season 6 data.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("2B2F7002-8121-4F8C-B01E-BF80BE80BD03")]
public class UnifyAgilityAttackSpeedPlugInSeason6 : UnifyAgilityAttackSpeedPlugInBase
{
    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

}
