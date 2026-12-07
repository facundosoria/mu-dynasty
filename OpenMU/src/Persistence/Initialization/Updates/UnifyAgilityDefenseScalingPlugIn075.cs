// <copyright file="UnifyAgilityDefenseScalingPlugIn075.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// This update makes agility contribute to armor and PvE/PvP defense rate the same way for every character
/// class, on the 0.75 data.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("3C3A8113-9232-4009-8D2F-C091CF91CE04")]
public class UnifyAgilityDefenseScalingPlugIn075 : UnifyAgilityDefenseScalingPlugInBase
{
    /// <inheritdoc />
    public override string DataInitializationKey => Version075.DataInitialization.Id;

}
