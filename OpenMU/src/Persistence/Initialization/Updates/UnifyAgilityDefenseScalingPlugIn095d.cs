// <copyright file="UnifyAgilityDefenseScalingPlugIn095d.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// This update makes agility contribute to armor and PvE/PvP defense rate the same way for every character
/// class, on the 0.95d data.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("4D4B9224-A343-410A-9E30-D1A2DA02DF05")]
public class UnifyAgilityDefenseScalingPlugIn095d : UnifyAgilityDefenseScalingPlugInBase
{
    /// <inheritdoc />
    public override string DataInitializationKey => Version095d.DataInitialization.Id;

}
