import { Component, computed, input } from '@angular/core';
import type { CharacterRankEntry, GuildRankEntry } from '@data-access/models';
import { formatNumber } from '@shared/util';
import { ClassBadge } from './class-badge';
import { GuildLogo } from './guild-logo';
import { levelText } from './level-text';

/** A short numbered ranking, for the home page. It asks for no data. */
@Component({
  selector: 'mu-ranking-list',
  imports: [ClassBadge, GuildLogo],
  templateUrl: './ranking-list.html',
  styleUrl: './ranking-list.css',
})
export class RankingList {
  readonly kind = input.required<'characters' | 'guilds'>();
  readonly entries = input.required<readonly CharacterRankEntry[] | readonly GuildRankEntry[]>();

  protected readonly characters = computed(() =>
    this.kind() === 'characters' ? (this.entries() as readonly CharacterRankEntry[]) : [],
  );
  protected readonly guilds = computed(() =>
    this.kind() === 'guilds' ? (this.entries() as readonly GuildRankEntry[]) : [],
  );

  protected readonly levelText = levelText;
  protected readonly formatNumber = formatNumber;
}
