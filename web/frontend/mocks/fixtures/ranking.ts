import type {
  CharacterClass,
  CharacterRankEntry,
  CharacterRankingPage,
  ClassFamily,
  GuildRankEntry,
  GuildRankingPage,
  GuildRef,
  PageMeta,
  PkRankEntry,
  PkRankingKind,
  PkRankingPage,
  PkState,
} from '../../src/app/data-access/models';
import {
  buildCharacterRankEntry,
  buildCharacterRankingPage,
  buildGuildRankEntry,
  buildGuildRankingPage,
  buildGuildRef,
  buildPkRankEntry,
  buildPkRankingPage,
} from '../../src/testing/factories';

export const RANKING_SEED = 20270115;
export const CHARACTER_COUNT = 240;
/** More than a page of fifty, so that the second page of the guilds has rows. */
export const GUILD_COUNT = 60;
export const KILLER_COUNT = 40;
export const HERO_COUNT = 25;
export const ONLINE_COUNT = 36;
export const GUILDED_COUNT = 168;

const MAX_LEVEL = 400;

/** The evolutions of each family: the first class, the second one and, last, the master. */
const EVOLUTIONS: Record<ClassFamily, readonly [string, ...string[]]> = {
  dw: ['Dark Wizard', 'Soul Master', 'Grand Master'],
  dk: ['Dark Knight', 'Blade Knight', 'Blade Master'],
  elf: ['Fairy Elf', 'Muse Elf', 'High Elf'],
  mg: ['Magic Gladiator', 'Duel Master'],
  dl: ['Dark Lord', 'Lord Emperor'],
  sum: ['Summoner', 'Bloody Summoner', 'Dimension Master'],
  rf: ['Rage Fighter', 'Fist Master'],
};
const FAMILIES = Object.keys(EVOLUTIONS) as ClassFamily[];

/** From this level on, a character without master levels shows its second class. */
const SECOND_CLASS_LEVEL = 220;

const SYLLABLES = [
  ...['al', 'bel', 'cor', 'dra', 'el', 'fen', 'gal', 'hel', 'ith', 'kor', 'lun', 'mor'],
  ...['nar', 'or', 'pyr', 'quil', 'ren', 'syl', 'tor', 'um', 'val', 'wyn', 'xan', 'zel'],
];

export type Random = () => number;

/** Mulberry32: a small generator that gives the same sequence for the same seed. */
export function seededRandom(seed: number): Random {
  let state = seed >>> 0;
  return () => {
    state = (state + 0x6d2b79f5) >>> 0;
    let mixed = Math.imul(state ^ (state >>> 15), state | 1);
    mixed ^= mixed + Math.imul(mixed ^ (mixed >>> 7), mixed | 61);
    return ((mixed ^ (mixed >>> 14)) >>> 0) / 0x100000000;
  };
}

function integer(random: Random, from: number, to: number): number {
  return from + Math.floor(random() * (to - from + 1));
}

function pick<T>(random: Random, values: readonly T[]): T {
  return values[integer(random, 0, values.length - 1)] as T;
}

function shuffled<T>(random: Random, values: readonly T[]): T[] {
  const copy = [...values];
  for (let last = copy.length - 1; last > 0; last--) {
    const other = integer(random, 0, last);
    [copy[last], copy[other]] = [copy[other] as T, copy[last] as T];
  }
  return copy;
}

/** A capitalized name of 4 to `longest` letters and digits that nobody has yet. */
function newName(random: Random, taken: Set<string>, longest: number): string {
  for (;;) {
    let name = pick(random, SYLLABLES) + pick(random, SYLLABLES);
    if (random() < 0.35) name += pick(random, SYLLABLES);
    if (random() < 0.15) name += String(integer(random, 1, 99));
    name = name.charAt(0).toUpperCase() + name.slice(1);
    const key = name.toLowerCase();
    if (name.length >= 4 && name.length <= longest && !taken.has(key)) {
      taken.add(key);
      return name;
    }
  }
}

function classOf(family: ClassFamily, level: number, masterLevel: number): CharacterClass {
  const names = EVOLUTIONS[family];
  const last = names.length - 1;
  const earned = level >= SECOND_CLASS_LEVEL ? last - 1 : 0;
  return { family, name: names[masterLevel > 0 ? last : earned] ?? names[0] };
}

/** A crest mirrored left to right, with two colours over a transparent ground. */
function newLogo(random: Random): string {
  const colors = [0, integer(random, 1, 15), integer(random, 1, 15)];
  return Array.from({ length: 8 }, () => {
    const half = Array.from({ length: 4 }, () => pick(random, colors).toString(16));
    return half.join('') + half.reverse().join('');
  }).join('');
}

type Character = Omit<CharacterRankEntry, 'rank'>;

const total = (character: Pick<Character, 'level' | 'masterLevel'>): number =>
  character.level + character.masterLevel;

/** The characters of the server, already in the order of the ranking. */
function newCharacters(random: Random): Character[] {
  const taken = new Set(['aldara', 'korven', 'morgath', 'umbra']);
  const drafts = Array.from({ length: CHARACTER_COUNT }, () => {
    const maxed = random() < 0.45;
    return {
      name: newName(random, taken, 10),
      family: pick(random, FAMILIES),
      level: maxed ? MAX_LEVEL : integer(random, 20, MAX_LEVEL - 1),
      masterLevel: maxed ? integer(random, 1, 250) : 0,
    };
  });
  const sorted = drafts.sort((a, b) => total(b) - total(a));
  const online = new Set(shuffled(random, [...sorted.keys()]).slice(0, ONLINE_COUNT));
  return sorted.map(({ family, name, level, masterLevel }, index) => {
    // The two characters of the examples of the contract.
    const named = index === 0 ? 'Aldara' : index === 56 ? 'Korven' : name;
    const owned = index === 0 ? 'elf' : index === 56 ? 'dk' : family;
    return buildCharacterRankEntry({
      name: named,
      class: classOf(owned, level, masterLevel),
      level,
      masterLevel,
      guild: null,
      online: online.has(index),
    });
  });
}

/** Gives a guild to seven of each ten; the first of them is the guild of the first place. */
function joinGuilds(random: Random, characters: readonly Character[]): Character[] {
  const taken = new Set(['umbra']);
  const guilds: GuildRef[] = Array.from({ length: GUILD_COUNT }, (_, index) =>
    index === 0 ? buildGuildRef() : { name: newName(random, taken, 8), logo: newLogo(random) },
  );
  const others = shuffled(random, [...characters.keys()].slice(1));
  const members = [0, ...others].slice(0, GUILDED_COUNT);
  const guildOf = new Map(
    // One member each first, so that no guild is left empty.
    members.map((member, order) => [member, guilds[order] ?? pick(random, guilds)]),
  );
  return characters.map((character, index) => ({
    ...character,
    guild: guildOf.get(index) ?? null,
  }));
}

/** Guilds by the sum of level and master level of their members. */
function guildRanking(characters: readonly Character[]): GuildRankEntry[] {
  const byName = new Map<string, { guild: GuildRef; members: Character[] }>();
  for (const character of characters) {
    if (!character.guild) continue;
    const entry = byName.get(character.guild.name) ?? { guild: character.guild, members: [] };
    entry.members.push(character);
    byName.set(character.guild.name, entry);
  }
  return [...byName.values()]
    .map(({ guild, members }) =>
      buildGuildRankEntry({
        ...guild,
        // The members arrive in the order of the ranking: the first leads.
        master: members[0]?.name ?? null,
        members: members.length,
        score: members.reduce((sum, member) => sum + total(member), 0),
      }),
    )
    .sort((a, b) => b.score - a.score)
    .map((guild, index) => ({ ...guild, rank: index + 1 }));
}

function killerState(kills: number): PkState {
  if (kills >= 30) return 'killer-2';
  return kills >= 10 ? 'killer-1' : 'warning';
}

const ranked = <T extends { rank: number }>(entries: readonly T[]): T[] =>
  entries.map((entry, index) => ({ ...entry, rank: index + 1 }));

function pkRankings(random: Random, characters: readonly Character[]) {
  const drawn = shuffled(random, characters).slice(0, KILLER_COUNT + HERO_COUNT);
  const entryOf = (character: Character, kills: number, state: PkState): PkRankEntry =>
    buildPkRankEntry({
      name: character.name,
      class: character.class,
      guild: character.guild,
      kills,
      state,
    });
  const killers = drawn
    .slice(0, KILLER_COUNT)
    .map((character, index) => {
      const kills = index === 0 ? 60 : integer(random, 1, 59);
      const named =
        index === 0
          ? { ...character, name: 'Morgath', class: classOf('mg', MAX_LEVEL, 1) }
          : character;
      return entryOf(named, kills, killerState(kills));
    })
    .sort((a, b) => b.kills - a.kills);
  const heroes = drawn
    .slice(KILLER_COUNT)
    .map((character, index) => ({ character, state: index < 10 ? 'hero' : 'light-hero' }) as const)
    // Heroes first, and within each state by level and master level.
    .sort((a, b) => a.state.localeCompare(b.state) || total(b.character) - total(a.character))
    .map(({ character, state }) => entryOf(character, 0, state));
  return { killers: ranked(killers), heroes: ranked(heroes) };
}

/** The whole ranking of the sample server; the same on every call. */
export function buildRankingWorld() {
  const random = seededRandom(RANKING_SEED);
  const characters = joinGuilds(random, newCharacters(random));
  return {
    characters,
    guilds: guildRanking(characters),
    ...pkRankings(random, characters),
  };
}

export type RankingWorld = ReturnType<typeof buildRankingWorld>;

/** Before the opening, and in the `empty` scenario, nobody is ranked. */
export const EMPTY_RANKING_WORLD: RankingWorld = {
  characters: [],
  guilds: [],
  killers: [],
  heroes: [],
};

interface Paging {
  readonly page: number;
  readonly size: number;
}

function paginate<T>(entries: readonly T[], { page, size }: Paging): PageMeta & { items: T[] } {
  const first = (page - 1) * size;
  return {
    page,
    size,
    totalItems: entries.length,
    totalPages: Math.ceil(entries.length / size),
    items: entries.slice(first, first + size),
  };
}

export interface CharacterFilters {
  readonly family?: ClassFamily | undefined;
  /** Ignored when who is connected is not known. */
  readonly online?: boolean | undefined;
}

/** The characters that pass the filters, with their place among them. */
export function rankedCharacters(
  world: RankingWorld,
  { family, online }: CharacterFilters,
): CharacterRankEntry[] {
  const filtered = world.characters.filter(
    (character) => (!family || character.class.family === family) && (!online || character.online),
  );
  return filtered.map((character, index) => ({ ...character, rank: index + 1 }));
}

export function characterRankingPage(
  world: RankingWorld,
  query: CharacterFilters & Paging & { readonly updatedAt: string; readonly onlineKnown: boolean },
): CharacterRankingPage {
  const { updatedAt, onlineKnown } = query;
  const online = onlineKnown && query.online;
  const entries = rankedCharacters(world, { family: query.family, online });
  return buildCharacterRankingPage({ ...paginate(entries, query), updatedAt, onlineKnown });
}

export function guildRankingPage(
  world: RankingWorld,
  query: Paging & { readonly updatedAt: string },
): GuildRankingPage {
  return buildGuildRankingPage({ ...paginate(world.guilds, query), updatedAt: query.updatedAt });
}

export function pkRankingPage(
  world: RankingWorld,
  query: Paging & { readonly kind: PkRankingKind; readonly updatedAt: string },
): PkRankingPage {
  return buildPkRankingPage({ ...paginate(world[query.kind], query), updatedAt: query.updatedAt });
}
