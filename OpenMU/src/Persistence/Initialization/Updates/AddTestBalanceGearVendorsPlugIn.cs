// <copyright file="AddTestBalanceGearVendorsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Persistence.Initialization.Items;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds two kinds of test-only vendor NPCs next to the Lorencia spawn point: one selling the T1
/// (lowest) real armor set of every playable class, and one selling every class's T1 real weapon -
/// all at +9, +11 and +13, common (no excellent options) but with Luck, for 1 zen each, so
/// combat/stat balance can be tested quickly without grinding for gear.
/// </summary>
/// <remarks>
/// Earlier attempts failed and were rolled back:
/// 1) Brand new item/NPC numbers (200-206 / 700-706) have no corresponding client-side model/graphic,
///    so the NPCs were invisible and the store items didn't render at all.
/// 2) Reusing an existing NPC number fixed the visuals, but Hanzo the Blacksmith's number (251)
///    carries his special repair/socket dialog client-side instead of the plain buy window.
/// 3) A naive fixed slot stride overflowed the store's actual (narrower) grid, hiding some items.
/// This version only reuses <b>real</b>, already-existing item Group/Numbers (so the client always
/// has a valid graphic) and "Alex" the merchant's NPC number (230, a plain generic merchant whose
/// client-side window is the standard item list). We never modify the real Alex or the real armor/
/// weapon items - we only create new, independent entities that reference them. Because the sold
/// items are the same Group/Number as the real sets, the 1 zen price is applied narrowly in
/// <see cref="GameLogic.PlayerActions.Items.BuyNpcItemAction"/> (only when buying from one of these
/// specific vendors, recognized by their designation prefix), instead of a global price override
/// that would have made the real sets cost 1 zen everywhere.
/// A single store's <see cref="Item.ItemSlot"/> is a <c>byte</c> (max 255), and 7 classes' full
/// armor sets (up to 5 pieces) at 3 levels each add up to far more grid space than that, so armor
/// items are packed across as many "ARM T1", "ARM T1-2", "ARM T1-3"... NPCs as needed (same idea
/// for weapons, as "WEP T1", "WEP T1-2"...), using a shelf packer based on each item's real
/// <see cref="ItemDefinition.Width"/>/<see cref="ItemDefinition.Height"/> so nothing overlaps.
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("6a2f6e2f-6a8d-4a41-9d0a-6a6f6a6b6a6c")]
public class AddTestBalanceGearVendorsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Add Test Balance Gear Vendors";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Adds T1 armor and weapon test vendors (splitting into more NPCs as needed) next to the Lorencia spawn, selling every class's real basic gear at +9/+11/+13 with Luck for 1 zen, for balance testing.";

    /// <summary>
    /// Designation prefix for the armor vendor(s). Also used by
    /// <see cref="GameLogic.PlayerActions.Items.BuyNpcItemAction"/> to recognize these specific
    /// NPCs and charge 1 zen, without affecting prices anywhere else.
    /// </summary>
    internal const string ArmorVendorPrefix = "ARM T1";

    /// <summary>
    /// Designation prefix for the weapon vendor(s). See <see cref="ArmorVendorPrefix"/>.
    /// </summary>
    internal const string WeaponVendorPrefix = "WEP T1";

    private const byte HelmGroup = (byte)ItemGroups.Helm;
    private const byte ArmorGroup = (byte)ItemGroups.Armor;
    private const byte PantsGroup = (byte)ItemGroups.Pants;
    private const byte GlovesGroup = (byte)ItemGroups.Gloves;
    private const byte BootsGroup = (byte)ItemGroups.Boots;
    private const byte SwordsGroup = (byte)ItemGroups.Swords;
    private const byte ScepterGroup = (byte)ItemGroups.Scepters;
    private const byte BowsGroup = (byte)ItemGroups.Bows;
    private const byte StaffGroup = (byte)ItemGroups.Staff;

    /// <summary>
    /// Alex (see NpcInitialization.cs), a plain generic merchant. Reused only for the client-side
    /// model/window - the real Alex NPC elsewhere on the map is untouched.
    /// </summary>
    private const short VendorModelNumber = 230;

    /// <summary>
    /// Width (in columns) of the merchant store grid, matching the store window the client renders
    /// (same convention as e.g. MerchantStores.cs "CreateWanderingMerchant", whose Helm/Armor/Pants/
    /// Boots/Gloves land at slots 0/16/40/56/72 - each a multiple of 8 apart, offset by that
    /// previous item's real height in rows).
    /// </summary>
    private const int GridWidth = 8;

    /// <summary>
    /// Safe upper bound for a store's highest <see cref="Item.ItemSlot"/> (a <c>byte</c>, so the
    /// hard cap is 255) - once the next item would land past this, the vendor "splits" into a new
    /// NPC and store instead of overflowing.
    /// </summary>
    private const int MaxSlot = 248;

    /// <summary>
    /// Per class: short code, which real armor set it can equip (by item Number, shared across the
    /// armor groups it's actually flagged for in the original game data), and its real basic T1
    /// weapon (Group/Number). Not every class is flagged for every piece of its shared set - e.g.
    /// Magic Gladiator can't wear the Leather Helm, and the Leather Gloves overload has no Rage
    /// Fighter flag at all - those pieces are simply left out of that class's list below.
    /// </summary>
    private static readonly (string Code, byte SetNumber, byte[] ArmorGroups, byte WeaponGroup, byte WeaponNumber)[] Classes =
    {
        ("BK", 5, new[] { HelmGroup, ArmorGroup, PantsGroup, GlovesGroup, BootsGroup }, SwordsGroup, 1), // Leather + Short Sword
        ("SM", 2, new[] { HelmGroup, ArmorGroup, PantsGroup, GlovesGroup, BootsGroup }, StaffGroup, 0), // Pad + Skull Staff
        ("ELF", 10, new[] { HelmGroup, ArmorGroup, PantsGroup, GlovesGroup, BootsGroup }, BowsGroup, 0), // Vine + Short Bow
        ("MG", 5, new[] { ArmorGroup, PantsGroup, GlovesGroup, BootsGroup }, SwordsGroup, 1), // Leather (no Helm) + Short Sword
        ("DL", 5, new[] { HelmGroup, ArmorGroup, PantsGroup, GlovesGroup, BootsGroup }, ScepterGroup, 8), // Leather + Battle Scepter
        ("RF", 5, new[] { HelmGroup, ArmorGroup, PantsGroup, BootsGroup }, SwordsGroup, 0), // Leather (no Gloves) + Kris
        ("SUM", 39, new[] { HelmGroup, ArmorGroup, PantsGroup, GlovesGroup, BootsGroup }, StaffGroup, 0), // Mistery (Summoner-exclusive) + Skull Staff
    };

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 07, 26, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Monsters.Any(m => (m.Designation.ToString() ?? string.Empty).StartsWith(ArmorVendorPrefix, StringComparison.Ordinal)))
        {
            // Already applied.
            return default;
        }

        var lorencia = gameConfiguration.Maps.FirstOrDefault(m => m.Number == Lorencia.Number);
        if (lorencia is null)
        {
            return default;
        }

        byte nextX = 201;
        const byte y = 121;

        var armorVendor = new VendorBuilder(context, gameConfiguration, lorencia, ArmorVendorPrefix, nextX, y);
        foreach (var (_, setNumber, armorGroups, _, _) in Classes)
        {
            foreach (byte level in new byte[] { 9, 11, 13 })
            {
                armorVendor.StartNewRow();
                foreach (var group in armorGroups)
                {
                    var definition = gameConfiguration.Items.First(i => i.Group == group && i.Number == setNumber);
                    armorVendor.AddItem(definition, level);
                }
            }
        }

        nextX = armorVendor.FinishAndGetNextX();

        var weaponVendor = new VendorBuilder(context, gameConfiguration, lorencia, WeaponVendorPrefix, nextX, y);
        foreach (var (_, _, _, weaponGroup, weaponNumber) in Classes)
        {
            foreach (byte level in new byte[] { 9, 11, 13 })
            {
                var weapon = gameConfiguration.Items.First(i => i.Group == weaponGroup && i.Number == weaponNumber);
                weaponVendor.AddItem(weapon, level);
            }
        }

        weaponVendor.FinishAndGetNextX();

        return default;
    }

    /// <summary>
    /// Packs items into one or more merchant stores/NPCs, using a shelf packer based on each item's
    /// real <see cref="ItemDefinition.Width"/>/<see cref="ItemDefinition.Height"/>, and starting a
    /// new NPC whenever the next item would exceed <see cref="MaxSlot"/>.
    /// </summary>
    private sealed class VendorBuilder
    {
        private readonly IContext _context;
        private readonly GameConfiguration _gameConfiguration;
        private readonly GameMapDefinition _map;
        private readonly string _namePrefix;
        private readonly byte _y;

        private byte _nextX;
        private int _npcIndex;
        private ItemStorage _store = null!;
        private int _rowStart;
        private int _col;
        private int _rowHeight;

        public VendorBuilder(IContext context, GameConfiguration gameConfiguration, GameMapDefinition map, string namePrefix, byte startX, byte y)
        {
            this._context = context;
            this._gameConfiguration = gameConfiguration;
            this._map = map;
            this._namePrefix = namePrefix;
            this._nextX = startX;
            this._y = y;
            this.StartNewStore();
        }

        /// <summary>
        /// Forces the next item onto a fresh row, even if the current one isn't full - used to keep
        /// each level (+9/+11/+13) or each class visually separated within the store.
        /// </summary>
        public void StartNewRow()
        {
            if (this._col > 0)
            {
                this._rowStart += this._rowHeight * GridWidth;
                this._col = 0;
                this._rowHeight = 0;
            }
        }

        public void AddItem(ItemDefinition definition, byte level)
        {
            var width = definition.Width;
            var height = definition.Height;

            if (this._col + width > GridWidth)
            {
                this._rowStart += this._rowHeight * GridWidth;
                this._col = 0;
                this._rowHeight = 0;
            }

            if (this._rowStart + this._col + width > MaxSlot)
            {
                this.FinishCurrentNpc();
                this.StartNewStore();
            }

            var luckOption = definition.PossibleItemOptions
                .SelectMany(o => o.PossibleOptions)
                .FirstOrDefault(o => o.OptionType == ItemOptionTypes.Luck);

            var storeItem = this._context.CreateNew<Item>();
            storeItem.Definition = definition;
            storeItem.Durability = definition.Durability;
            storeItem.Level = level;
            storeItem.ItemSlot = (byte)(this._rowStart + this._col);

            if (luckOption is not null)
            {
                var optionLink = this._context.CreateNew<ItemOptionLink>();
                optionLink.ItemOption = luckOption;
                storeItem.ItemOptions.Add(optionLink);
            }

            this._store.Items.Add(storeItem);

            this._col += width;
            this._rowHeight = Math.Max(this._rowHeight, height);
        }

        /// <summary>
        /// Flushes the last (possibly partially filled) NPC and returns the next free X coordinate
        /// for whatever gets spawned after this vendor group.
        /// </summary>
        public byte FinishAndGetNextX()
        {
            this.FinishCurrentNpc();
            return this._nextX;
        }

        private void StartNewStore()
        {
            this._store = this._context.CreateNew<ItemStorage>();
            this._rowStart = 0;
            this._col = 0;
            this._rowHeight = 0;
            this._npcIndex++;
        }

        private void FinishCurrentNpc()
        {
            if (this._store.Items.Count == 0)
            {
                return;
            }

            var designation = this._npcIndex == 1 ? this._namePrefix : $"{this._namePrefix}-{this._npcIndex}";

            var npc = this._context.CreateNew<MonsterDefinition>();
            npc.Number = VendorModelNumber;
            npc.Designation = designation;
            npc.NpcWindow = NpcWindow.Merchant;
            npc.ObjectKind = NpcObjectKind.PassiveNpc;
            npc.MerchantStore = this._store;
            this._gameConfiguration.Monsters.Add(npc);

            // Note: intentionally not calling SetGuid(npc.Number) - since all vendors share the
            // same Number (for the model/window), that would produce identical, colliding Guids.
            // CreateNew<MonsterDefinition>() already assigns a random unique Guid.
            var spawn = this._context.CreateNew<MonsterSpawnArea>();
            this._map.MonsterSpawns.Add(spawn);
            spawn.GameMap = this._map;
            spawn.MonsterDefinition = npc;
            spawn.Quantity = 1;
            spawn.SpawnTrigger = SpawnTrigger.Automatic;
            spawn.Direction = Direction.South;
            spawn.X1 = this._nextX;
            spawn.X2 = this._nextX;
            spawn.Y1 = this._y;
            spawn.Y2 = this._y;

            this._nextX += 2;
        }
    }
}
