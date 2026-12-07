// <copyright file="UnifyAgilityAttackSpeedPlugIn095d.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// This update makes agility contribute to attack speed the same way for every character class, on the 0.95d data.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("1A1E6F91-7010-4E7B-AF0D-AE7FAD7FAC02")]
public class UnifyAgilityAttackSpeedPlugIn095d : UnifyAgilityAttackSpeedPlugInBase
{
    /// <inheritdoc />
    public override string DataInitializationKey => Version095d.DataInitialization.Id;

}
