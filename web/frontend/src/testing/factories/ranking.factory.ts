import type {
  CharacterClass,
  CharacterRankEntry,
  CharacterRankingPage,
  GuildRankEntry,
  GuildRankingPage,
  GuildRef,
  PkRankEntry,
  PkRankingPage,
  RankingPageMeta,
} from '../../app/data-access/models';
import { buildPageMeta } from './common.factory';
import { factory } from './factory';

const GUILD_LOGO = '0000000000111100012222100123321001233210012222100011110000000000';

export const buildCharacterClass = factory<CharacterClass>(() => ({
  family: 'elf',
  name: 'High Elf',
}));

export const buildGuildRef = factory<GuildRef>(() => ({ name: 'Umbra', logo: GUILD_LOGO }));

export const buildRankingPageMeta = factory<RankingPageMeta>(() => ({
  ...buildPageMeta({ size: 50 }),
  updatedAt: '2027-01-20T02:10:00Z',
}));

export const buildCharacterRankEntry = factory<CharacterRankEntry>(() => ({
  rank: 1,
  name: 'Aldara',
  class: buildCharacterClass(),
  level: 400,
  masterLevel: 212,
  guild: buildGuildRef(),
  online: true,
}));

export const buildCharacterRankingPage = factory<CharacterRankingPage>(() => ({
  ...buildRankingPageMeta(),
  onlineKnown: true,
  items: [buildCharacterRankEntry()],
}));

export const buildGuildRankEntry = factory<GuildRankEntry>(() => ({
  rank: 1,
  name: 'Umbra',
  logo: GUILD_LOGO,
  master: 'Aldara',
  members: 24,
  score: 11840,
}));

export const buildGuildRankingPage = factory<GuildRankingPage>(() => ({
  ...buildRankingPageMeta(),
  items: [buildGuildRankEntry()],
}));

export const buildPkRankEntry = factory<PkRankEntry>(() => ({
  rank: 1,
  name: 'Morgath',
  class: buildCharacterClass({ family: 'mg', name: 'Duel Master' }),
  guild: null,
  kills: 37,
  state: 'killer-2',
}));

export const buildPkRankingPage = factory<PkRankingPage>(() => ({
  ...buildRankingPageMeta(),
  items: [buildPkRankEntry()],
}));
