// <copyright file="PackModels.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.MuControl.Models;

/// <summary>
/// A single requested socket option within a saved item pack entry.
/// </summary>
public sealed record ItemPackSocketEntry(byte Index, int Element, byte Number, byte Level);

/// <summary>
/// One item, with every option, inside a saved item pack.
/// </summary>
public sealed record ItemPackEntry(
    string DisplayName,
    byte ItemGroup,
    short ItemNumber,
    byte Level,
    byte Durability,
    byte Count,
    bool Skill,
    bool Luck,
    byte OptionLevel,
    byte ExcellentMask,
    byte AncientDiscriminator,
    byte AncientBonusLevel,
    byte WingOption,
    IReadOnlyList<ItemPackSocketEntry> Sockets,
    byte SocketBonusNumber);

/// <summary>
/// A named, saved list of items (with full options) that can be applied to a character in one action.
/// </summary>
public sealed record ItemPackDto(Guid Id, string Name, DateTimeOffset CreatedAtUtc, IReadOnlyList<ItemPackEntry> Items);
