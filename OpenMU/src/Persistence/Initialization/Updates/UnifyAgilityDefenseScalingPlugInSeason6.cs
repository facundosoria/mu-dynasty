// <copyright file="UnifyAgilityDefenseScalingPlugInSeason6.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// This update makes agility contribute to armor and PvE/PvP defense rate the same way for every character
/// class, on the Season 6 data.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("5E5CA335-B454-421B-AF41-E2B3EB13F006")]
public class UnifyAgilityDefenseScalingPlugInSeason6 : UnifyAgilityDefenseScalingPlugInBase
{
    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

}
