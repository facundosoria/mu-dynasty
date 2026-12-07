import { Component } from '@angular/core';
import type { CharacterRankEntry, ClassFamily, GuildRankEntry } from '@data-access/models';
import {
  CLASS_FAMILY_LABELS,
  ClassBadge,
  GuildLogo,
  GuildTag,
  OnlineDot,
  RankingList,
  RankingListSkeleton,
} from '@widgets/ranking';

/** Three crests mirrored left to right, as the ones of the sample server. */
const CRESTS: readonly { readonly name: string; readonly logo: string }[] = [
  { name: 'Umbra', logo: '0000000000111100012222100123321001233210012222100011110000000000' },
  { name: 'Aurora', logo: 'b000000bbb0000bb0bb66bb000666600006666000bb66bb0bb0000bbb000000b' },
  { name: 'Ocaso', logo: '4444444445555554405555040005500000055000005555000555555055555555' },
];

const FAMILIES = Object.entries(CLASS_FAMILY_LABELS) as [ClassFamily, string][];

const CHARACTERS: readonly CharacterRankEntry[] = [
  ['Aldara', 'elf', 'High Elf', 212],
  ['Korven', 'dk', 'Blade Master', 198],
  ['Morgath', 'mg', 'Duel Master', 0],
].map(([name, family, evolution, masterLevel], index) => ({
  rank: index + 1,
  name: name as string,
  class: { family: family as ClassFamily, name: evolution as string },
  level: 400,
  masterLevel: masterLevel as number,
  guild: null,
  online: true,
}));

const GUILDS: readonly GuildRankEntry[] = CRESTS.map((crest, index) => ({
  ...crest,
  rank: index + 1,
  master: null,
  members: 24 - index,
  score: 11840 - index * 940,
}));

/** The ranking widgets of W4c in `/_kit`. */
@Component({
  selector: 'mu-w4c-kit',
  imports: [ClassBadge, GuildLogo, GuildTag, OnlineDot, RankingList, RankingListSkeleton],
  templateUrl: './w4c.kit.html',
  host: { class: 'mu-stack' },
})
export class W4cKit {
  protected readonly crests = CRESTS;
  protected readonly families = FAMILIES;
  protected readonly characters = CHARACTERS;
  protected readonly guilds = GUILDS;
}
