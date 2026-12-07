// <copyright file="PveBalanceWorld.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Balance;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The world the PVE balance measurements run in: the real Season 6 configuration, initialized once in memory,
/// plus factories for a character of a given build and for the reference monster.
/// </summary>
/// <remarks>
/// The point of using the real configuration instead of hand-built mocks is that every divisor, every class
/// multiplier and every weapon table comes from the same source the live server reads. A measurement taken here
/// cannot drift away from the game the way a reimplemented formula would.
/// </remarks>
public sealed class PveBalanceWorld : IDisposable
{
    /// <summary>
    /// The private, empty map the measurements take place on. Using an empty map keeps the harness from spawning
    /// the hundreds of monsters a regular map would bring along.
    /// </summary>
    private const short TestGroundsMapNumber = 82;

    /// <summary>
    /// How far ahead of the character the middle of a spot stands. Two tiles is inside the range of every skill
    /// of the game, so the shape of the spot is never what puts a skill out of range.
    /// </summary>
    private const int SpotCentreDistance = 2;

    private readonly InMemoryPersistenceContextProvider _contextProvider;
    private readonly GameContext _gameContext;
    private readonly Dictionary<string, Player> _buffers = new();
    private Point? _combatPoint;

    private PveBalanceWorld(InMemoryPersistenceContextProvider contextProvider, GameContext gameContext, GameConfiguration configuration)
    {
        this._contextProvider = contextProvider;
        this._gameContext = gameContext;
        this.Configuration = configuration;
    }

    /// <summary>
    /// Gets the initialized game configuration.
    /// </summary>
    public GameConfiguration Configuration { get; }

    /// <summary>
    /// Creates the world. This runs the full data initialization and takes a few seconds.
    /// </summary>
    /// <returns>The created world.</returns>
    public static async ValueTask<PveBalanceWorld> CreateAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        var configuration = (await contextProvider.CreateNewConfigurationContext().GetAsync<GameConfiguration>().ConfigureAwait(false)).First();

        // The recovery timer would tick over every player on every map while we measure. It changes nothing about
        // the damage, but it costs time in a sweep of millions of hits.
        configuration.RecoveryInterval = int.MaxValue;

        var mapInitializer = new MapInitializer(configuration, new NullLogger<MapInitializer>(), NullDropGenerator.Instance, null);

        // No plug-in configurations on purpose: the damage pipeline has no plug-in points, so leaving them out
        // costs no fidelity and keeps the measurement free of anything that reacts to events.
        var plugInManager = new PlugInManager(null, new NullLoggerFactory(), null, null);
        var gameContext = new GameContext(configuration, contextProvider, mapInitializer, new NullLoggerFactory(), plugInManager, NullDropGenerator.Instance, new ConfigurationChangeMediator());
        mapInitializer.PlugInManager = gameContext.PlugInManager;
        mapInitializer.PathFinderPool = gameContext.PathFinderPool;

        return new PveBalanceWorld(contextProvider, gameContext, configuration);
    }

    /// <summary>
    /// Creates a player for the given build, at the level, resets and stat distribution the build asks for, with
    /// its weapon equipped at the given refinement level.
    /// </summary>
    /// <param name="build">The build.</param>
    /// <param name="itemLevel">The refinement level of the weapon.</param>
    /// <returns>The player, already in the world.</returns>
    public async ValueTask<Player> CreatePlayerAsync(BalanceBuild build, byte itemLevel)
    {
        return await this.CreatePlayerAsync(build, itemLevel, null).ConfigureAwait(false);
    }

    /// <summary>
    /// Creates a player whose hits are counted by the given recorder, so that the skills which hit a
    /// variable number of times can be measured by running the real skill action.
    /// </summary>
    /// <param name="build">The build.</param>
    /// <param name="itemLevel">The refinement level of the weapon.</param>
    /// <param name="recorder">The recorder, or <c>null</c> for a player without one.</param>
    /// <returns>The player, already in the world.</returns>
    public async ValueTask<Player> CreatePlayerAsync(BalanceBuild build, byte itemLevel, HitRecorder? recorder)
    {
        return await this.CreatePlayerAsync(build, itemLevel, recorder, null).ConfigureAwait(false);
    }

    /// <summary>
    /// Creates a player which knows some skills on top of the attacking ones its class qualifies for, which is
    /// what a buff caster needs: the buffs are not attacking skills, so nothing else would teach them.
    /// </summary>
    /// <param name="build">The build.</param>
    /// <param name="itemLevel">The refinement level of the weapon.</param>
    /// <param name="recorder">The recorder, or <c>null</c> for a player without one.</param>
    /// <param name="extraSkills">The numbers of the additional skills to learn.</param>
    /// <returns>The player, already in the world.</returns>
    public async ValueTask<Player> CreatePlayerAsync(BalanceBuild build, byte itemLevel, HitRecorder? recorder, IEnumerable<short>? extraSkills)
    {
        using var context = this._contextProvider.CreateNewContext(this.Configuration);
        var characterClass = this.Configuration.CharacterClasses.FirstOrDefault(c => c.Name.ValueInNeutralLanguage == build.ClassName)
                             ?? throw new InvalidOperationException($"The character class '{build.ClassName}' is not in the configuration.");

        var account = context.CreateNew<Account>();
        account.LoginName = build.Name;

        var combatPoint = await this.GetCombatPointAsync().ConfigureAwait(false);
        var character = context.CreateNew<Character>();
        character.Name = build.Name;
        character.CharacterClass = characterClass;
        character.Inventory = context.CreateNew<ItemStorage>();
        character.CurrentMap = this.Configuration.Maps.First(map => map.Number == TestGroundsMapNumber);
        character.PositionX = combatPoint.X;
        character.PositionY = combatPoint.Y;
        account.Characters.Add(character);

        this.ApplyStats(context, character, build);
        this.LearnSkills(context, character, characterClass, extraSkills);

        var player = new BalancePlayer(this._gameContext, recorder) { Account = account };
        await player.PlayerState.TryAdvanceToAsync(PlayerState.LoginScreen).ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.Authenticated).ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.CharacterSelection).ConfigureAwait(false);
        await player.SetSelectedCharacterAsync(character).ConfigureAwait(false);

        await this.EquipAsync(context, player, build.WeaponName, itemLevel).ConfigureAwait(false);
        if (build.AmmunitionName is { } ammunitionName)
        {
            await this.EquipAsync(context, player, ammunitionName, 0).ConfigureAwait(false);
        }

        // The raven is not an accessory: the dark lord is contracted together with it, so a measurement
        // without it describes a different class. See RavenModel.
        if (build.PetName is { } petName)
        {
            await this.EquipAsync(context, player, petName, build.PetLevel).ConfigureAwait(false);
        }

        // The summoner's book goes where a shield would. It is refined like the weapon, because it is the item
        // the whole curse half of her kit is paid for with: measuring it at +0 next to a +13 stick would be
        // measuring a character nobody plays.
        if (build.OffHandName is { } offHandName)
        {
            await this.EquipAsync(context, player, offHandName, itemLevel).ConfigureAwait(false);
        }

        return player;
    }

    /// <summary>
    /// Puts the whole party's buffs on a character, each one cast by a character of the class which owns it,
    /// built with the same level, resets and stat budget as the one being measured.
    /// </summary>
    /// <param name="target">The character to buff.</param>
    /// <returns>The buffs which were applied, with the caster of each one.</returns>
    /// <remarks>
    /// The magnitudes are never entered by hand: <see cref="Player.CreateMagicEffectPowerUp"/> reads them off the
    /// caster's own attributes, the same call the game makes when a player presses the key. Re-applying a buff
    /// refreshes it, so a long measurement can call this again instead of racing the durations.
    /// </remarks>
    public async ValueTask<IReadOnlyList<(PartyBuff Buff, Player Caster)>> ApplyPartyBuffsAsync(Player target)
    {
        var applied = new List<(PartyBuff, Player)>();
        foreach (var buff in PartyBuffs.All)
        {
            var caster = buff.SelfCast ? target : await this.GetBufferAsync(buff).ConfigureAwait(false);
            if (buff.SelfCast && target.SelectedCharacter?.CharacterClass?.Name.ValueInNeutralLanguage != buff.ClassName)
            {
                // A buff nobody can hand over only exists for its own class.
                continue;
            }

            if (caster.SkillList?.GetSkill((ushort)buff.Skill) is not { } skillEntry)
            {
                throw new InvalidOperationException($"'{caster.SelectedCharacter?.Name}' has not learned {buff.Skill}.");
            }

            await target.ApplyMagicEffectAsync(caster, skillEntry).ConfigureAwait(false);
            applied.Add((buff, caster));
        }

        return applied;
    }

    /// <summary>
    /// Gets the character which casts a buff, creating it the first time it is asked for.
    /// </summary>
    /// <param name="buff">The buff.</param>
    /// <returns>The caster.</returns>
    public async ValueTask<Player> GetBufferAsync(PartyBuff buff)
    {
        var key = $"{buff.ClassName}/{buff.ArchetypeName}";
        if (this._buffers.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var build = BalanceBuilds.All.FirstOrDefault(b => b.ClassName == buff.ClassName && b.ArchetypeName == buff.ArchetypeName)
                    ?? throw new InvalidOperationException($"There is no build '{buff.ArchetypeName}' of the class '{buff.ClassName}' to cast {buff.Skill} with.");
        var skills = PartyBuffs.All
            .Where(b => b.ClassName == buff.ClassName && b.ArchetypeName == buff.ArchetypeName)
            .Select(b => (short)b.Skill)
            .ToList();

        // The caster's own weapon is refined at zero: not one of the buffs reads anything off it.
        var player = await this.CreatePlayerAsync(build, 0, null, skills).ConfigureAwait(false);
        this._buffers.Add(key, player);
        return player;
    }

    /// <summary>
    /// Creates the reference monster the damage is measured against, on the same map as the players.
    /// </summary>
    /// <param name="designation">The designation of the monster, e.g. "Iron Wheel".</param>
    /// <returns>The monster.</returns>
    public async ValueTask<Monster> CreateReferenceMonsterAsync(string designation)
    {
        var definition = this.Configuration.Monsters.FirstOrDefault(m => m.Designation.ValueInNeutralLanguage == designation)
                         ?? throw new InvalidOperationException($"The monster '{designation}' is not in the configuration.");
        var map = await this._gameContext.GetMapAsync(TestGroundsMapNumber.ToUnsigned()).ConfigureAwait(false)
                  ?? throw new InvalidOperationException("The test grounds map could not be created.");
        var combatPoint = await this.GetCombatPointAsync().ConfigureAwait(false);

        var spawnArea = new MonsterSpawnArea
        {
            MonsterDefinition = definition,
            GameMap = map.Definition,
            X1 = combatPoint.X,
            Y1 = combatPoint.Y,
            X2 = combatPoint.X,
            Y2 = combatPoint.Y,
            Quantity = 1,
        };

        var monster = new Monster(
            spawnArea,
            definition,
            map,
            NullDropGenerator.Instance,
            new Mock<INpcIntelligence>().Object,
            this._gameContext.PlugInManager,
            this._gameContext.PathFinderPool);
        monster.Initialize();
        return monster;
    }

    /// <summary>
    /// Creates the reference monster at a given distance from where the players stand, so that the skills
    /// whose hit chance or hit count depends on the distance can be measured at several ranges.
    /// </summary>
    /// <param name="designation">The designation of the monster.</param>
    /// <param name="distance">The wanted distance in tiles.</param>
    /// <returns>The monster, or <c>null</c> when the map has no valid tile at that distance.</returns>
    public async ValueTask<Monster?> CreateMonsterAtDistanceAsync(string designation, int distance)
    {
        var definition = this.Configuration.Monsters.FirstOrDefault(m => m.Designation.ValueInNeutralLanguage == designation)
                         ?? throw new InvalidOperationException($"The monster '{designation}' is not in the configuration.");
        var map = await this._gameContext.GetMapAsync(TestGroundsMapNumber.ToUnsigned()).ConfigureAwait(false)
                  ?? throw new InvalidOperationException("The test grounds map could not be created.");
        var origin = await this.GetCombatPointAsync().ConfigureAwait(false);

        // Straight along one axis first, so that the direction stays the same at every distance and the
        // frustum of a directed skill is not what changes between two measurements.
        var candidates = new[]
        {
            new Point((byte)Math.Clamp(origin.X + distance, 0, byte.MaxValue), origin.Y),
            new Point((byte)Math.Clamp(origin.X - distance, 0, byte.MaxValue), origin.Y),
            new Point(origin.X, (byte)Math.Clamp(origin.Y + distance, 0, byte.MaxValue)),
            new Point(origin.X, (byte)Math.Clamp(origin.Y - distance, 0, byte.MaxValue)),
        };

        var spot = candidates.FirstOrDefault(p => map.Terrain.WalkMap[p.X, p.Y] && !map.Terrain.SafezoneMap[p.X, p.Y]);
        if (spot == default)
        {
            return null;
        }

        return await this.CreateMonsterAtAsync(definition, map, spot).ConfigureAwait(false);
    }

    /// <summary>
    /// Creates a spot: several monsters packed in front of where the players stand, which is what an area skill
    /// exists for and what a single monster can never measure.
    /// </summary>
    /// <param name="designation">The designation of the monster.</param>
    /// <param name="count">How many monsters the spot holds.</param>
    /// <returns>The monsters, ordered from the closest to the furthest. The list can be shorter than asked for
    /// when the terrain has no room.</returns>
    /// <remarks>
    /// <para>
    /// The shape is a decision, not a detail: a row of monsters across the character favours a wide cone, and a
    /// column of them favours a line. This one is a clump - one monster two tiles ahead, its neighbours to each
    /// side and one in front and one behind it - which is what a pack walking into a character looks like, and
    /// which gives a cone, a line and a circle each something to hit.
    /// </para>
    /// <para>
    /// The direction is the one <see cref="CreateMonsterAtDistanceAsync"/> uses, so a directed skill points at
    /// the group the same way in every measurement.
    /// </para>
    /// </remarks>
    public async ValueTask<IReadOnlyList<Monster>> CreateMonsterSpotAsync(string designation, int count)
    {
        var definition = this.Configuration.Monsters.FirstOrDefault(m => m.Designation.ValueInNeutralLanguage == designation)
                         ?? throw new InvalidOperationException($"The monster '{designation}' is not in the configuration.");
        var map = await this._gameContext.GetMapAsync(TestGroundsMapNumber.ToUnsigned()).ConfigureAwait(false)
                  ?? throw new InvalidOperationException("The test grounds map could not be created.");
        var origin = await this.GetCombatPointAsync().ConfigureAwait(false);

        bool IsFree(int x, int y) => x is >= 0 and <= byte.MaxValue
                                     && y is >= 0 and <= byte.MaxValue
                                     && map.Terrain.WalkMap[x, y]
                                     && !map.Terrain.SafezoneMap[x, y];

        // The same four directions, in the same order, as the single monster placement.
        (int X, int Y)[] directions = [(1, 0), (-1, 0), (0, 1), (0, -1)];
        var direction = directions.FirstOrDefault(d => IsFree(origin.X + d.X, origin.Y + d.Y));
        if (direction == default)
        {
            return Array.Empty<Monster>();
        }

        var side = (X: -direction.Y, Y: direction.X);
        var monsters = new List<Monster>();

        // Rings around a centre two tiles ahead: the middle first, then its four neighbours, then the corners.
        (int Depth, int Lateral)[] offsets =
        [
            (0, 0),
            (0, 1), (0, -1), (1, 0), (-1, 0),
            (1, 1), (1, -1), (-1, 1), (-1, -1),
            (2, 0), (2, 1), (2, -1),
        ];

        foreach (var (depthOffset, lateralOffset) in offsets)
        {
            if (monsters.Count >= count)
            {
                break;
            }

            var x = origin.X + (direction.X * (SpotCentreDistance + depthOffset)) + (side.X * lateralOffset);
            var y = origin.Y + (direction.Y * (SpotCentreDistance + depthOffset)) + (side.Y * lateralOffset);
            if (!IsFree(x, y))
            {
                continue;
            }

            monsters.Add(await this.CreateMonsterAtAsync(definition, map, new Point((byte)x, (byte)y)).ConfigureAwait(false));
        }

        return monsters;
    }

    /// <summary>
    /// Gets the skills of a class which can be used to attack a monster: they are cast rather than passive, they
    /// deal a damage type the pipeline knows, and they are not master skills - a master skill needs points in the
    /// master tree, which is out of the scope declared in <c>00-reglas.md</c>.
    /// </summary>
    /// <param name="className">The name of the character class.</param>
    /// <returns>The attacking skills, ordered by their skill number.</returns>
    /// <remarks>
    /// Deliberately <b>not</b> filtered on <see cref="Skill.AttackDamage"/>. A skill with no flat damage of its
    /// own still hits for the character's base damage times its multipliers - the rage fighter's Killing Blow is
    /// exactly that, and it lands four times per use. Asking for damage above zero silently dropped those.
    /// </remarks>
    public IEnumerable<Skill> GetAttackSkills(string className)
    {
        var characterClass = this.Configuration.CharacterClasses.First(c => c.Name.ValueInNeutralLanguage == className);
        return this.Configuration.Skills
            .Where(skill => skill.QualifiedCharacters.Contains(characterClass))
            .Where(skill => skill.DamageType is DamageType.Physical or DamageType.Wizardry or DamageType.Curse)
            .Where(skill => skill.SkillType is SkillType.DirectHit or SkillType.AreaSkillAutomaticHits or SkillType.AreaSkillExplicitHits or SkillType.AreaSkillExplicitTarget)
            .Where(skill => skill.MasterDefinition is null)
            .OrderBy(skill => skill.Number);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        this._gameContext.Dispose();
    }

    /// <summary>
    /// Finds a spot on the test grounds where the fight can take place: walkable, and outside the safe zone the
    /// map has around its respawn hub. A monster refuses to spawn in a safe zone, so hard-coding a coordinate next
    /// to the spawn gate is exactly what does not work.
    /// </summary>
    private async ValueTask<Point> GetCombatPointAsync()
    {
        if (this._combatPoint is { } cached)
        {
            return cached;
        }

        var map = await this._gameContext.GetMapAsync(TestGroundsMapNumber.ToUnsigned()).ConfigureAwait(false)
                  ?? throw new InvalidOperationException("The test grounds map could not be created.");
        var terrain = map.Terrain;

        // Spiralling out from the middle of the map keeps the fight close to where a player would walk in.
        for (var radius = 0; radius < 120; radius++)
        {
            for (var x = 128 - radius; x <= 128 + radius; x++)
            {
                for (var y = 128 - radius; y <= 128 + radius; y++)
                {
                    if (x is < 0 or > byte.MaxValue || y is < 0 or > byte.MaxValue)
                    {
                        continue;
                    }

                    if (terrain.WalkMap[x, y] && !terrain.SafezoneMap[x, y])
                    {
                        this._combatPoint = new Point((byte)x, (byte)y);
                        return this._combatPoint.Value;
                    }
                }
            }
        }

        throw new InvalidOperationException("The test grounds map has no walkable spot outside its safe zone.");
    }

    /// <summary>
    /// Puts one monster on a given tile of the map and adds it to the world.
    /// </summary>
    /// <param name="definition">The monster definition.</param>
    /// <param name="map">The map.</param>
    /// <param name="spot">Where it goes.</param>
    /// <returns>The monster.</returns>
    private async ValueTask<Monster> CreateMonsterAtAsync(MonsterDefinition definition, GameMap map, Point spot)
    {
        var spawnArea = new MonsterSpawnArea
        {
            MonsterDefinition = definition,
            GameMap = map.Definition,
            X1 = spot.X,
            Y1 = spot.Y,
            X2 = spot.X,
            Y2 = spot.Y,
            Quantity = 1,
        };

        var monster = new Monster(
            spawnArea,
            definition,
            map,
            NullDropGenerator.Instance,
            new Mock<INpcIntelligence>().Object,
            this._gameContext.PlugInManager,
            this._gameContext.PathFinderPool);
        monster.Initialize();
        await map.AddAsync(monster).ConfigureAwait(false);
        return monster;
    }

    private void ApplyStats(IContext context, Character character, BalanceBuild build)
    {
        var characterClass = character.CharacterClass!;
        void SetStat(AttributeDefinition definition, float value)
        {
            var existing = character.Attributes.FirstOrDefault(a => a.Definition == definition);
            if (existing is null)
            {
                character.Attributes.Add(context.CreateNew<StatAttribute>(definition, value));
            }
            else
            {
                existing.Value = value;
            }
        }

        float ClassBase(AttributeDefinition definition) =>
            characterClass.StatAttributes.FirstOrDefault(a => a.Attribute == definition)?.BaseValue ?? 0;

        SetStat(Stats.Level, build.Level);
        SetStat(Stats.Resets, build.Resets);
        SetStat(Stats.BaseStrength, ClassBase(Stats.BaseStrength) + build.PointsIn(Stats.BaseStrength));
        SetStat(Stats.BaseAgility, ClassBase(Stats.BaseAgility) + build.PointsIn(Stats.BaseAgility));
        SetStat(Stats.BaseVitality, ClassBase(Stats.BaseVitality) + build.PointsIn(Stats.BaseVitality));
        SetStat(Stats.BaseEnergy, ClassBase(Stats.BaseEnergy) + build.PointsIn(Stats.BaseEnergy));
        if (characterClass.StatAttributes.Any(a => a.Attribute == Stats.BaseLeadership))
        {
            SetStat(Stats.BaseLeadership, ClassBase(Stats.BaseLeadership) + build.PointsIn(Stats.BaseLeadership));
        }

        // The dark knight starts in the safe zone by definition; measuring from inside it would be misleading.
        SetStat(Stats.IsInSafezone, 0);
    }

    private void LearnSkills(IContext context, Character character, CharacterClass characterClass, IEnumerable<short>? extraSkills)
    {
        var skills = this.GetAttackSkills(characterClass.Name.ValueInNeutralLanguage).ToList();
        foreach (var number in extraSkills ?? Enumerable.Empty<short>())
        {
            var skill = this.Configuration.Skills.FirstOrDefault(s => s.Number == number)
                        ?? throw new InvalidOperationException($"The skill number {number} is not in the configuration.");
            if (skills.All(s => s.Number != number))
            {
                skills.Add(skill);
            }
        }

        foreach (var skill in skills)
        {
            var entry = context.CreateNew<SkillEntry>();
            entry.Skill = skill;
            entry.Level = 0;
            character.LearnedSkills.Add(entry);
        }
    }

    private async ValueTask EquipAsync(IContext context, Player player, string itemName, byte itemLevel)
    {
        var definition = this.Configuration.Items.FirstOrDefault(i => i.Name.ValueInNeutralLanguage == itemName)
                         ?? throw new InvalidOperationException($"The item '{itemName}' is not in the configuration.");
        var item = context.CreateNew<Item>();
        item.Definition = definition;
        item.Level = itemLevel;
        item.Durability = definition.Durability;

        // The slot comes from the item itself. A bow belongs in the right hand and its arrows in the left, so a
        // hard-coded slot would quietly leave the elf unarmed.
        var slot = (byte)definition.ItemSlot!.ItemSlots.Min();
        if (!await player.Inventory!.AddItemAsync(slot, item).ConfigureAwait(false))
        {
            throw new InvalidOperationException($"'{player.SelectedCharacter!.Name}' could not equip '{itemName}' in slot {slot}. Check the item's stat requirements against the build's allocation.");
        }
    }

    /// <summary>
    /// A player whose view plug-ins are mocks, so that nothing tries to talk to a client which isn't there.
    /// </summary>
    private sealed class BalancePlayer : Player
    {
        private readonly HitRecorder? _recorder;

        public BalancePlayer(IGameContext gameContext, HitRecorder? recorder)
            : base(gameContext)
        {
            this._recorder = recorder;
        }

        protected override ICustomPlugInContainer<IViewPlugIn> CreateViewPlugInContainer()
        {
            return this._recorder is null
                ? new MockViewPlugInContainer()
                : new RecordingViewPlugInContainer(this._recorder);
        }
    }
}
