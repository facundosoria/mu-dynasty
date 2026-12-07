// <copyright file="ActionRequests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

using MUnique.OpenMU.MuControl.Models;

namespace MUnique.OpenMU.MuControl.Requests;

/// <summary>
/// Drops an item near a live character.
/// </summary>
public sealed class DropItemNearPlayerRequest
{
    /// <summary>
    /// Gets or sets the target character.
    /// </summary>
    [Required]
    [StringLength(10, MinimumLength = 1)]
    public string TargetCharacter { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the item group.
    /// </summary>
    [Range(0, byte.MaxValue)]
    public byte ItemGroup { get; set; }

    /// <summary>
    /// Gets or sets the item number.
    /// </summary>
    [Range(0, short.MaxValue)]
    public short ItemNumber { get; set; }

    /// <summary>
    /// Gets or sets the item level.
    /// </summary>
    [Range(0, byte.MaxValue)]
    [JsonPropertyName("level")]
    public byte Level { get; set; }

    /// <summary>
    /// Gets or sets the durability.
    /// </summary>
    [Range(0, byte.MaxValue)]
    [JsonPropertyName("durability")]
    public byte Durability { get; set; }

    /// <summary>
    /// Gets or sets the item count.
    /// </summary>
    [Range(1, byte.MaxValue)]
    public byte Count { get; set; } = 1;

    /// <summary>
    /// Gets or sets a value indicating whether the item should have its skill.
    /// </summary>
    public bool Skill { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the item should have luck.
    /// </summary>
    public bool Luck { get; set; }

    /// <summary>
    /// Gets or sets the normal option level.
    /// </summary>
    public byte OptionLevel { get; set; }

    /// <summary>
    /// Gets or sets the excellent-option bitmask.
    /// </summary>
    public byte ExcellentMask { get; set; }

    /// <summary>
    /// Gets or sets the ancient-set discriminator.
    /// </summary>
    public byte AncientDiscriminator { get; set; }

    /// <summary>
    /// Gets or sets the ancient bonus level.
    /// </summary>
    public byte AncientBonusLevel { get; set; } = 1;

    /// <summary>
    /// Gets or sets the wing bonus option number (1-4), for third-class wings.
    /// </summary>
    public byte WingOption { get; set; }

    /// <summary>
    /// Gets or sets the requested socket options, one entry per socket slot.
    /// </summary>
    public IList<ItemSocketRequest> Sockets { get; set; } = new List<ItemSocketRequest>();

    /// <summary>
    /// Gets or sets the socket bonus option number.
    /// </summary>
    public byte SocketBonusNumber { get; set; }

    /// <summary>
    /// Gets or sets the drop radius.
    /// </summary>
    [Range(0, 10)]
    public byte Radius { get; set; } = 1;

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    public bool DryRun { get; set; }
}

/// <summary>
/// A single requested socket option, targeting one socket slot of an item.
/// </summary>
public sealed class ItemSocketRequest
{
    /// <summary>
    /// Gets or sets the socket slot index (0-based).
    /// </summary>
    [Range(0, byte.MaxValue)]
    public byte Index { get; set; }

    /// <summary>
    /// Gets or sets the socket element (0 Fire, 1 Water, 2 Ice, 3 Wind, 4 Lightning, 5 Earth).
    /// </summary>
    [Range(0, 5)]
    public int Element { get; set; }

    /// <summary>
    /// Gets or sets the sub-option number within the element (0-5).
    /// </summary>
    [Range(0, byte.MaxValue)]
    public byte Number { get; set; }

    /// <summary>
    /// Gets or sets the seed level (1-5).
    /// </summary>
    [Range(1, 5)]
    public byte Level { get; set; } = 1;
}

/// <summary>
/// Adds an item, with every possible option, directly into a character's inventory or vault.
/// Works whether the character is currently online or offline.
/// </summary>
public sealed class CharacterItemRequest
{
    /// <summary>
    /// Gets or sets the target character.
    /// </summary>
    [Required]
    [StringLength(10, MinimumLength = 1)]
    public string TargetCharacter { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the target storage ("Inventory" or "Vault").
    /// </summary>
    [Required]
    public string Storage { get; set; } = "Inventory";

    /// <summary>
    /// Gets or sets the item group.
    /// </summary>
    [Range(0, byte.MaxValue)]
    public byte ItemGroup { get; set; }

    /// <summary>
    /// Gets or sets the item number.
    /// </summary>
    [Range(0, short.MaxValue)]
    public short ItemNumber { get; set; }

    /// <summary>
    /// Gets or sets the item level.
    /// </summary>
    [Range(0, byte.MaxValue)]
    public byte Level { get; set; }

    /// <summary>
    /// Gets or sets the durability.
    /// </summary>
    [Range(0, byte.MaxValue)]
    public byte Durability { get; set; }

    /// <summary>
    /// Gets or sets the requested stack count, for stackable items.
    /// </summary>
    [Range(1, byte.MaxValue)]
    public byte Count { get; set; } = 1;

    /// <summary>
    /// Gets or sets a value indicating whether the item should have its skill.
    /// </summary>
    public bool Skill { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the item should have luck.
    /// </summary>
    public bool Luck { get; set; }

    /// <summary>
    /// Gets or sets the normal option level.
    /// </summary>
    public byte OptionLevel { get; set; }

    /// <summary>
    /// Gets or sets the excellent-option bitmask.
    /// </summary>
    public byte ExcellentMask { get; set; }

    /// <summary>
    /// Gets or sets the ancient-set discriminator.
    /// </summary>
    public byte AncientDiscriminator { get; set; }

    /// <summary>
    /// Gets or sets the ancient bonus level.
    /// </summary>
    public byte AncientBonusLevel { get; set; } = 1;

    /// <summary>
    /// Gets or sets the wing bonus option number (1-4), for third-class wings.
    /// </summary>
    public byte WingOption { get; set; }

    /// <summary>
    /// Gets or sets the requested socket options, one entry per socket slot.
    /// </summary>
    public IList<ItemSocketRequest> Sockets { get; set; } = new List<ItemSocketRequest>();

    /// <summary>
    /// Gets or sets the socket bonus option number.
    /// </summary>
    public byte SocketBonusNumber { get; set; }

    /// <summary>
    /// Gets or sets an explicit destination slot within the target storage (e.g. an equip slot: 0
    /// left hand, 1 right hand, 2 helm, 3 armor, 4 pants, 5 gloves, 6 boots, 7 wings, 8 ring/pet, 9
    /// pendant). When set, the item is placed there instead of the first free slot. Fails if occupied.
    /// </summary>
    public byte? TargetSlot { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    public bool DryRun { get; set; }
}

/// <summary>
/// Creates a new character on an existing account, at an arbitrary class, level and reset count.
/// Unlike normal character creation, the target class does not need to be flagged creatable, so a GM
/// can create a character directly at its final evolution (e.g. Grand Master) for testing.
/// </summary>
public sealed class CreateCharacterRequest
{
    /// <summary>
    /// Gets or sets the login name of the account the character is created on.
    /// </summary>
    [Required]
    [StringLength(20, MinimumLength = 1)]
    public string LoginName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the character name.
    /// </summary>
    [Required]
    [StringLength(10, MinimumLength = 1)]
    public string CharacterName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the character class by its configured display name (e.g. "Grand Master"), matched
    /// case-insensitively. Takes precedence over <see cref="CharacterClassNumber"/> when both are set.
    /// </summary>
    public string? CharacterClassName { get; set; }

    /// <summary>
    /// Gets or sets the character class by its configured number. Only used when
    /// <see cref="CharacterClassName"/> is not set.
    /// </summary>
    public byte? CharacterClassNumber { get; set; }

    /// <summary>
    /// Gets or sets the character level. Mirrors the in-game <c>/setlevel</c> GM command: only the
    /// level stat is set, no level-up points are granted for the skipped levels.
    /// </summary>
    [Range(1, short.MaxValue)]
    public int Level { get; set; } = 1;

    /// <summary>
    /// Gets or sets the reset count. Mirrors the in-game <c>/setresets</c> GM command.
    /// </summary>
    [Range(0, 1000)]
    public int Resets { get; set; }

    /// <summary>
    /// Gets or sets the number of unspent level-up (stat) points the character starts with.
    /// Defaults to 0; negative values are rejected.
    /// </summary>
    public int LevelUpPoints { get; set; }

    /// <summary>
    /// Gets or sets the character status: <c>normal</c> (default) or <c>gameMaster</c>,
    /// matched case-insensitively.
    /// </summary>
    public string? CharacterStatus { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    public bool DryRun { get; set; }
}

/// <summary>
/// Removes a single item, identified by its persisted id, from a character's inventory or vault.
/// </summary>
public sealed class RemoveCharacterItemRequest
{
    /// <summary>
    /// Gets or sets the target character.
    /// </summary>
    [Required]
    [StringLength(10, MinimumLength = 1)]
    public string TargetCharacter { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the target storage ("Inventory" or "Vault").
    /// </summary>
    [Required]
    public string Storage { get; set; } = "Inventory";

    /// <summary>
    /// Gets or sets the persisted id of the item to remove.
    /// </summary>
    [Required]
    public Guid ItemId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    public bool DryRun { get; set; }
}

/// <summary>
/// Applies a saved item pack to a character's inventory or vault.
/// </summary>
public sealed class ApplyItemPackRequest
{
    /// <summary>
    /// Gets or sets the target character.
    /// </summary>
    [Required]
    [StringLength(10, MinimumLength = 1)]
    public string TargetCharacter { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the target storage ("Inventory" or "Vault").
    /// </summary>
    [Required]
    public string Storage { get; set; } = "Inventory";

    /// <summary>
    /// Gets or sets the id of the pack to apply.
    /// </summary>
    [Required]
    public Guid PackId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    public bool DryRun { get; set; }
}

/// <summary>
/// Saves (creates or updates) a named item pack.
/// </summary>
public sealed class SaveItemPackRequest
{
    /// <summary>
    /// Gets or sets the pack id. Omitted (or empty) to create a new pack.
    /// </summary>
    public Guid? Id { get; set; }

    /// <summary>
    /// Gets or sets the pack name.
    /// </summary>
    [Required]
    [StringLength(80, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the items in the pack.
    /// </summary>
    [Required]
    [MinLength(1)]
    public IList<ItemPackEntryRequest> Items { get; set; } = new List<ItemPackEntryRequest>();

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    public bool DryRun { get; set; }
}

/// <summary>
/// One item, with every option, inside a <see cref="SaveItemPackRequest"/>.
/// </summary>
public sealed class ItemPackEntryRequest
{
    /// <summary>
    /// Gets or sets a human-readable label for this entry (e.g. the item's name at save time).
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the item group.
    /// </summary>
    [Range(0, byte.MaxValue)]
    public byte ItemGroup { get; set; }

    /// <summary>
    /// Gets or sets the item number.
    /// </summary>
    [Range(0, short.MaxValue)]
    public short ItemNumber { get; set; }

    /// <summary>
    /// Gets or sets the item level.
    /// </summary>
    public byte Level { get; set; }

    /// <summary>
    /// Gets or sets the durability.
    /// </summary>
    public byte Durability { get; set; }

    /// <summary>
    /// Gets or sets the requested stack count, for stackable items.
    /// </summary>
    [Range(1, byte.MaxValue)]
    public byte Count { get; set; } = 1;

    /// <summary>
    /// Gets or sets a value indicating whether the item should have its skill.
    /// </summary>
    public bool Skill { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the item should have luck.
    /// </summary>
    public bool Luck { get; set; }

    /// <summary>
    /// Gets or sets the normal option level.
    /// </summary>
    public byte OptionLevel { get; set; }

    /// <summary>
    /// Gets or sets the excellent-option bitmask.
    /// </summary>
    public byte ExcellentMask { get; set; }

    /// <summary>
    /// Gets or sets the ancient-set discriminator.
    /// </summary>
    public byte AncientDiscriminator { get; set; }

    /// <summary>
    /// Gets or sets the ancient bonus level.
    /// </summary>
    public byte AncientBonusLevel { get; set; } = 1;

    /// <summary>
    /// Gets or sets the wing bonus option number.
    /// </summary>
    public byte WingOption { get; set; }

    /// <summary>
    /// Gets or sets the requested socket options.
    /// </summary>
    public IList<ItemSocketRequest> Sockets { get; set; } = new List<ItemSocketRequest>();

    /// <summary>
    /// Gets or sets the socket bonus option number.
    /// </summary>
    public byte SocketBonusNumber { get; set; }
}

/// <summary>
/// Deletes an item pack.
/// </summary>
public sealed class DeleteItemPackRequest
{
    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    public bool DryRun { get; set; }
}

/// <summary>
/// Gives money to a live character.
/// </summary>
public sealed class GiveMoneyRequest
{
    /// <summary>
    /// Gets or sets the target character.
    /// </summary>
    [Required]
    [StringLength(10, MinimumLength = 1)]
    public string TargetCharacter { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the amount.
    /// </summary>
    [JsonConverter(typeof(MUnique.OpenMU.Interfaces.Serialization.CanonicalUnsigned64JsonConverter))]
    public ulong Amount { get; set; }

    /// <summary>
    /// Gets or sets the mode.
    /// </summary>
    [Required]
    [RegularExpression("^(add|set)$")]
    public string Mode { get; set; } = "add";

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    public bool DryRun { get; set; }
}

/// <summary>
/// Summons monsters near a live character.
/// </summary>
public sealed class SummonMonsterRequest
{
    /// <summary>
    /// Gets or sets the target character.
    /// </summary>
    [Required]
    [StringLength(10, MinimumLength = 1)]
    public string TargetCharacter { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the monster number.
    /// </summary>
    [Range(0, short.MaxValue)]
    public short MonsterNumber { get; set; }

    /// <summary>
    /// Gets or sets the count.
    /// </summary>
    [Range(1, 20)]
    public byte Count { get; set; } = 1;

    /// <summary>
    /// Gets or sets the radius.
    /// </summary>
    [Range(0, 10)]
    public byte Radius { get; set; } = 3;

    /// <summary>
    /// Gets or sets a value indicating whether the AI is active.
    /// </summary>
    public bool ActiveAi { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    public bool DryRun { get; set; }
}

/// <summary>
/// Teleports a live character.
/// </summary>
public sealed class TeleportRequest
{
    /// <summary>
    /// Gets or sets the target character.
    /// </summary>
    [Required]
    [StringLength(10, MinimumLength = 1)]
    public string TargetCharacter { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the target map number.
    /// </summary>
    [Range(0, ushort.MaxValue)]
    public ushort MapNumber { get; set; }

    /// <summary>
    /// Gets or sets the x coordinate.
    /// </summary>
    [Range(0, byte.MaxValue)]
    public byte X { get; set; }

    /// <summary>
    /// Gets or sets the y coordinate.
    /// </summary>
    [Range(0, byte.MaxValue)]
    public byte Y { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    public bool DryRun { get; set; }
}

/// <summary>
/// Broadcasts a message.
/// </summary>
public sealed class BroadcastRequest
{
    /// <summary>
    /// Gets or sets the message.
    /// </summary>
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    public bool DryRun { get; set; }
}

/// <summary>
/// Disconnects a live character.
/// </summary>
public sealed class DisconnectRequest
{
    /// <summary>
    /// Gets or sets the target character.
    /// </summary>
    [Required]
    [StringLength(10, MinimumLength = 1)]
    public string TargetCharacter { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    public bool DryRun { get; set; }
}

/// <summary>
/// Creates a persistent monster spawn area ("spot") on a game map.
/// </summary>
public sealed class CreateSpawnAreaRequest
{
    /// <summary>
    /// Gets or sets the map number.
    /// </summary>
    [Range(0, short.MaxValue)]
    [JsonPropertyName("mapNumber")]
    public short MapNumber { get; set; }

    /// <summary>
    /// Gets or sets the optional discriminator, to select one of multiple definitions with the same map number.
    /// </summary>
    [JsonPropertyName("discriminator")]
    public int? Discriminator { get; set; }

    /// <summary>
    /// Gets or sets the monster number.
    /// </summary>
    [Range(0, short.MaxValue)]
    [JsonPropertyName("monsterNumber")]
    public short MonsterNumber { get; set; }

    /// <summary>
    /// Gets or sets the monster quantity. A normal spot uses 5, a hot spot uses 7.
    /// </summary>
    [Range(1, 50)]
    [JsonPropertyName("quantity")]
    public short Quantity { get; set; } = 5;

    /// <summary>
    /// Gets or sets the x coordinate of the center of the area.
    /// </summary>
    [Range(0, byte.MaxValue)]
    [JsonPropertyName("centerX")]
    public byte CenterX { get; set; }

    /// <summary>
    /// Gets or sets the y coordinate of the center of the area.
    /// </summary>
    [Range(0, byte.MaxValue)]
    [JsonPropertyName("centerY")]
    public byte CenterY { get; set; }

    /// <summary>
    /// Gets or sets the radius around the center which the area covers.
    /// </summary>
    [Range(0, 64)]
    [JsonPropertyName("radius")]
    public byte Radius { get; set; } = 5;

    /// <summary>
    /// Gets or sets the spawn direction, as the name of the runtime direction enum.
    /// "Undefined" results in a random direction per spawn.
    /// </summary>
    /// <remarks>
    /// It defaults to "Undefined" rather than null, because the runtime binds this field to a
    /// non-nullable enum and would reject an explicit null.
    /// </remarks>
    [JsonPropertyName("direction")]
    public string Direction { get; set; } = "Undefined";

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }
}

/// <summary>
/// Removes a single live monster from a game map.
/// </summary>
public sealed class RemoveMonsterRequest
{
    /// <summary>
    /// Gets or sets the server id.
    /// </summary>
    [Range(0, int.MaxValue)]
    [JsonPropertyName("serverId")]
    public int ServerId { get; set; }

    /// <summary>
    /// Gets or sets the map number.
    /// </summary>
    [Range(0, short.MaxValue)]
    [JsonPropertyName("mapNumber")]
    public short MapNumber { get; set; }

    /// <summary>
    /// Gets or sets the optional discriminator.
    /// </summary>
    [JsonPropertyName("discriminator")]
    public int? Discriminator { get; set; }

    /// <summary>
    /// Gets or sets the runtime object id of the monster.
    /// </summary>
    [Range(0, ushort.MaxValue)]
    [JsonPropertyName("monsterId")]
    public int MonsterId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }
}

/// <summary>
/// Removes every live monster from a game map.
/// </summary>
public sealed class ClearMapMonstersRequest
{
    /// <summary>
    /// Gets or sets the server id.
    /// </summary>
    [Range(0, int.MaxValue)]
    [JsonPropertyName("serverId")]
    public int ServerId { get; set; }

    /// <summary>
    /// Gets or sets the map number.
    /// </summary>
    [Range(0, short.MaxValue)]
    [JsonPropertyName("mapNumber")]
    public short MapNumber { get; set; }

    /// <summary>
    /// Gets or sets the optional discriminator.
    /// </summary>
    [JsonPropertyName("discriminator")]
    public int? Discriminator { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }
}

/// <summary>
/// Deletes a monster spawn area.
/// </summary>
public sealed class DeleteSpawnAreaRequest
{
    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }
}

/// <summary>
/// Moves an existing monster spawn area to a new center, keeping its identity.
/// </summary>
public sealed class MoveSpawnAreaRequest
{
    /// <summary>
    /// Gets or sets the new x coordinate of the center of the area.
    /// </summary>
    [Range(0, byte.MaxValue)]
    [JsonPropertyName("centerX")]
    public byte CenterX { get; set; }

    /// <summary>
    /// Gets or sets the new y coordinate of the center of the area.
    /// </summary>
    [Range(0, byte.MaxValue)]
    [JsonPropertyName("centerY")]
    public byte CenterY { get; set; }

    /// <summary>
    /// Gets or sets the radius around the center which the area covers.
    /// </summary>
    [Range(0, 64)]
    [JsonPropertyName("radius")]
    public byte Radius { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }
}

/// <summary>
/// Creates an account.
/// </summary>
public sealed class CreateAccountRequest
{
    /// <summary>
    /// Gets or sets the login name.
    /// </summary>
    [Required]
    [StringLength(10, MinimumLength = 1)]
    [JsonPropertyName("loginName")]
    public string LoginName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the password.
    /// </summary>
    [Required]
    [StringLength(20, MinimumLength = 8)]
    [JsonPropertyName("password")]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the e-mail address.
    /// </summary>
    [StringLength(256)]
    [JsonPropertyName("email")]
    public string? Email { get; set; }

    /// <summary>
    /// Gets or sets the security code.
    /// </summary>
    [StringLength(10)]
    [JsonPropertyName("securityCode")]
    public string? SecurityCode { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }
}

/// <summary>
/// Changes an account state.
/// </summary>
public sealed class ChangeAccountStateRequest
{
    /// <summary>
    /// Gets or sets the state.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    [JsonPropertyName("state")]
    public AccountState State { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }
}

/// <summary>
/// Changes an account password.
/// </summary>
public sealed class ChangeAccountPasswordRequest
{
    /// <summary>
    /// Gets or sets the password.
    /// </summary>
    [Required]
    [StringLength(20, MinimumLength = 8)]
    [JsonPropertyName("password")]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }
}

/// <summary>
/// Updates an account.
/// </summary>
public sealed class UpdateAccountRequest
{
    /// <summary>
    /// Gets or sets the login name.
    /// </summary>
    [Required]
    [StringLength(10, MinimumLength = 1)]
    [JsonPropertyName("loginName")]
    public string LoginName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the new password.
    /// </summary>
    [StringLength(20, MinimumLength = 8)]
    [JsonPropertyName("password")]
    public string? Password { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the account is locked.
    /// </summary>
    [JsonPropertyName("locked")]
    public bool? Locked { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }
}

/// <summary>
/// Force-starts a game event on the next periodic tick.
/// </summary>
public sealed class EventStartRequest
{
    /// <summary>
    /// Gets or sets the optional target server id. When <see langword="null"/>, the event is
    /// force-started on every game server on which it is currently active.
    /// </summary>
    [JsonPropertyName("serverId")]
    public int? ServerId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }
}

/// <summary>
/// Enables or disables a plugin (used both for game events and for the generic plugin page).
/// </summary>
public sealed class PlugInEnabledRequest
{
    /// <summary>
    /// Gets or sets a value indicating whether the plugin should be enabled.
    /// </summary>
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }
}

/// <summary>
/// Changes the schedule and presentation of a game event. Fields left <see langword="null"/> keep
/// their current value.
/// </summary>
public sealed class EventScheduleRequest
{
    /// <summary>
    /// Gets or sets the times of day, as <c>HH:mm</c> in UTC, at which the event starts.
    /// </summary>
    [JsonPropertyName("times")]
    public IList<string>? Times { get; set; }

    /// <summary>
    /// Gets or sets the days on which the event may start. An empty list means every day.
    /// </summary>
    [JsonPropertyName("daysOfWeek")]
    public IList<string>? DaysOfWeek { get; set; }

    /// <summary>
    /// Gets or sets how long the event lasts once it started, in minutes.
    /// </summary>
    [Range(1, 1440)]
    [JsonPropertyName("durationMinutes")]
    public double? DurationMinutes { get; set; }

    /// <summary>
    /// Gets or sets the announcement shown to players when the event starts.
    /// </summary>
    [StringLength(200)]
    [JsonPropertyName("startMessage")]
    public string? StartMessage { get; set; }

    /// <summary>
    /// Gets or sets the announcement shown to players when the event ends.
    /// </summary>
    [StringLength(200)]
    [JsonPropertyName("endMessage")]
    public string? EndMessage { get; set; }

    /// <summary>
    /// Gets or sets the rate multiplier, for the events which have one.
    /// </summary>
    [Range(1, 21)]
    [JsonPropertyName("multiplier")]
    public double? Multiplier { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }
}

/// <summary>
/// Replaces the raw custom configuration JSON of a plugin.
/// </summary>
public sealed class PlugInConfigurationRequest
{
    /// <summary>
    /// Gets or sets the configuration as JSON.
    /// </summary>
    [Required]
    [JsonPropertyName("configuration")]
    public string Configuration { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }
}

/// <summary>
/// Force-starts an operator-triggered, time-limited experience or drop rate boost event.
/// </summary>
public sealed class RateBoostRequest
{
    /// <summary>
    /// Gets or sets the optional target server id. When <see langword="null"/>, the boost is started
    /// on every game server on which the corresponding boost plugin is active.
    /// </summary>
    [JsonPropertyName("serverId")]
    public int? ServerId { get; set; }

    /// <summary>
    /// Gets or sets the percentage increase, e.g. 100 for a +100% (double) boost.
    /// </summary>
    [Range(1, 2000)]
    [JsonPropertyName("percentIncrease")]
    public double PercentIncrease { get; set; }

    /// <summary>
    /// Gets or sets the boost duration, in hours.
    /// </summary>
    [Range(0.05, 168)]
    [JsonPropertyName("durationHours")]
    public double DurationHours { get; set; }

    /// <summary>
    /// Gets or sets an optional custom event name/announcement.
    /// </summary>
    [StringLength(200)]
    [JsonPropertyName("eventName")]
    public string? EventName { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }
}

/// <summary>
/// Sets the live player capacity of a game server.
/// </summary>
public sealed class ServerCapacityRequest
{
    /// <summary>
    /// Gets or sets the new maximum player count.
    /// </summary>
    [Range(1, short.MaxValue)]
    [JsonPropertyName("maximumPlayers")]
    public int MaximumPlayers { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request is a preview only.
    /// </summary>
    [JsonPropertyName("dryRun")]
    public bool DryRun { get; set; }
}
