import { describe, expect, it } from 'vitest';
import {
  buildRankingWorld,
  CHARACTER_COUNT,
  characterRankingPage,
  GUILD_COUNT,
  GUILDED_COUNT,
  HERO_COUNT,
  KILLER_COUNT,
  ONLINE_COUNT,
  rankedCharacters,
  seededRandom,
} from './ranking';

const world = buildRankingWorld();
const total = ({ level, masterLevel }: { level: number; masterLevel: number }) =>
  level + masterLevel;
const descending = (values: readonly number[]) =>
  values.every((value, index) => index === 0 || value <= (values[index - 1] ?? 0));

describe('seededRandom', () => {
  it('repeats its sequence for a seed, between zero and one', () => {
    const sequence = (seed: number) => Array.from({ length: 100 }, seededRandom(seed));

    expect(sequence(20270115)).toEqual(sequence(20270115));
    expect(sequence(20270115)).not.toEqual(sequence(20270116));
    expect(sequence(1).every((value) => value >= 0 && value < 1)).toBe(true);
  });
});

describe('ranking fixture', () => {
  it('is the same on every call', () => {
    expect(buildRankingWorld()).toEqual(world);
  });

  it('has 240 characters with names of 4 to 10 letters and digits, none twice', () => {
    const names = world.characters.map((character) => character.name);

    expect(names).toHaveLength(CHARACTER_COUNT);
    expect(new Set(names.map((name) => name.toLowerCase())).size).toBe(CHARACTER_COUNT);
    expect(names.every((name) => /^[A-Za-z0-9]{4,10}$/.test(name))).toBe(true);
  });

  it('orders them by level and master level, which only a level 400 has', () => {
    expect(descending(world.characters.map(total))).toBe(true);
    expect(
      world.characters.every(({ level, masterLevel }) => masterLevel === 0 || level === 400),
    ).toBe(true);
    expect(world.characters.some(({ level }) => level < 400)).toBe(true);
  });

  it('has the characters of the examples in their places', () => {
    expect(world.characters[0]?.name).toBe('Aldara');
    expect(world.characters[56]?.name).toBe('Korven');
    expect(world.killers[0]?.name).toBe('Morgath');
  });

  it('puts 15 % of them online and 70 % in a guild', () => {
    expect(world.characters.filter((character) => character.online)).toHaveLength(ONLINE_COUNT);
    expect(world.characters.filter((character) => character.guild)).toHaveLength(GUILDED_COUNT);
    expect(ONLINE_COUNT / CHARACTER_COUNT).toBe(0.15);
    expect(GUILDED_COUNT / CHARACTER_COUNT).toBe(0.7);
  });

  it('scores each guild with the real sum of its members', () => {
    expect(world.guilds).toHaveLength(GUILD_COUNT);
    for (const guild of world.guilds) {
      const members = world.characters.filter((character) => character.guild?.name === guild.name);
      expect(guild.members).toBe(members.length);
      expect(guild.score).toBe(members.reduce((sum, member) => sum + total(member), 0));
      expect(guild.master).toBe(members[0]?.name);
    }
    expect(descending(world.guilds.map((guild) => guild.score))).toBe(true);
    expect(world.guilds.map((guild) => guild.rank)).toEqual(
      Array.from({ length: GUILD_COUNT }, (_, index) => index + 1),
    );
  });

  it('lists 40 killers by their kills and 25 heroes by their state', () => {
    expect(world.killers).toHaveLength(KILLER_COUNT);
    expect(descending(world.killers.map((killer) => killer.kills))).toBe(true);
    expect(world.killers.every((killer) => killer.kills > 0)).toBe(true);

    expect(world.heroes).toHaveLength(HERO_COUNT);
    const states = world.heroes.map((hero) => hero.state);
    expect(states).toEqual([...states].sort());
    expect(new Set(states)).toEqual(new Set(['hero', 'light-hero']));
    const killers = new Set(world.killers.map((killer) => killer.name));
    expect(world.heroes.some((hero) => killers.has(hero.name))).toBe(false);
  });

  it('numbers the places within the filters', () => {
    const elves = rankedCharacters(world, { family: 'elf', online: true });

    expect(elves.length).toBeGreaterThan(0);
    expect(elves.every(({ online, class: owned }) => online && owned.family === 'elf')).toBe(true);
    expect(elves.map((elf) => elf.rank)).toEqual(elves.map((_, index) => index + 1));
  });

  it('ignores the online filter when who is connected is unknown', () => {
    const query = { online: true, page: 1, size: 50, updatedAt: '2027-01-20T02:10:00Z' };

    expect(characterRankingPage(world, { ...query, onlineKnown: false }).totalItems).toBe(240);
    expect(characterRankingPage(world, { ...query, onlineKnown: true }).totalItems).toBe(36);
  });
});
