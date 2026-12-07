// <copyright file="IDiskSpaceProbe.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

/// <summary>Tells how much space is free.</summary>
internal interface IDiskSpaceProbe
{
    /// <summary>Gets the free bytes of the drive of a folder.</summary>
    /// <param name="directory">The folder.</param>
    /// <returns>The free bytes which the current user may use.</returns>
    long GetAvailableBytes(string directory);
}
