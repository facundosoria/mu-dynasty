// <copyright file="UnifyAgilityAttackSpeedPlugIn075.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// This update makes agility contribute to attack speed the same way for every character class, on the 0.75 data.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("0F0D5E80-6F09-4D6A-9E9C-9D6E9C6E9B01")]
public class UnifyAgilityAttackSpeedPlugIn075 : UnifyAgilityAttackSpeedPlugInBase
{
    /// <inheritdoc />
    public override string DataInitializationKey => Version075.DataInitialization.Id;

}
