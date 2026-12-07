import { Component, computed, inject } from '@angular/core';
import type { ListGuildRankingParams } from '@data-access/models';
import { listGuildRankingResource } from '@data-access/ranking';
import { formatNumber } from '@shared/util';
import { GuildLogo } from '@widgets/ranking';
import { RANKING_PAGE_SIZE, RankingQuery } from '../../ranking-query';
import { itemsOf, rankingState, updatedAtOf } from '../../ranking-state';
import { RankingBoard } from '../ranking-board/ranking-board';
import { RankingFreshness } from '../ranking-freshness/ranking-freshness';
import { RankingCell, type RankingColumn, SHARED_COLUMNS } from '../ranking-table/ranking-cell';

const COLUMNS: readonly RankingColumn[] = [
  SHARED_COLUMNS.place,
  { id: 'logo', header: $localize`Escudo`, place: 'head' },
  { id: 'name', header: $localize`Guild`, place: 'head', rowHeader: true },
  { id: 'master', header: $localize`Maestro`, place: 'more' },
  { id: 'members', header: $localize`Miembros`, place: 'more', numeric: true },
  { id: 'score', header: $localize`Puntaje`, place: 'main', numeric: true },
];

/** The guilds by the levels of their members. */
@Component({
  selector: 'mu-guilds-tab',
  imports: [GuildLogo, RankingBoard, RankingCell, RankingFreshness],
  templateUrl: './guilds-tab.html',
  styleUrl: '../ranking-tab.css',
})
export class GuildsTab {
  protected readonly query = inject(RankingQuery);

  private readonly params = computed((): ListGuildRankingParams => {
    return { page: this.query.page(), size: RANKING_PAGE_SIZE };
  });
  protected readonly ranking = listGuildRankingResource(this.params);
  protected readonly state = rankingState(this.ranking);
  protected readonly updatedAt = computed(() => updatedAtOf(this.state()));

  protected readonly rows = computed(() => itemsOf(this.state()));

  protected readonly columns = COLUMNS;
  protected readonly formatNumber = formatNumber;
}
