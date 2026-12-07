// <copyright file="AccountState.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.MuControl.Models;

/// <summary>
/// MuControl account state.
/// </summary>
public enum AccountState
{
    /// <summary>
    /// The account is available.
    /// </summary>
    Normal = 0,

    /// <summary>
    /// The account is banned.
    /// </summary>
    Banned = 1,

    /// <summary>
    /// The account is temporarily banned.
    /// </summary>
    TemporarilyBanned = 2,
}
