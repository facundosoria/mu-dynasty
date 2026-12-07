import { Component, computed, inject } from '@angular/core';
import type { ListPkRankingParams, PkRankEntry } from '@data-access/models';
import { listPkRankingResource } from '@data-access/ranking';
import { Badge } from '@shared/ui';
import { formatNumber } from '@shared/util';
import { ClassBadge, GuildTag } from '@widgets/ranking';
import { type PkList, RANKING_PAGE_SIZE, RankingQuery } from '../../ranking-query';
import { itemsOf, rankingState, updatedAtOf } from '../../ranking-state';
import { type ChipOption, RankingChips } from '../ranking-chips/ranking-chips';
import { RankingBoard } from '../ranking-board/ranking-board';
import { RankingFreshness } from '../ranking-freshness/ranking-freshness';
import { RankingCell, type RankingColumn, SHARED_COLUMNS } from '../ranking-table/ranking-cell';
import { PK_STATE_BADGES, type PkStateBadge } from './pk-states';

const COLUMNS: readonly RankingColumn[] = [
  SHARED_COLUMNS.place,
  SHARED_COLUMNS.character,
  SHARED_COLUMNS.class,
  SHARED_COLUMNS.guild,
  { id: 'kills', header: $localize`Muertes`, place: 'more', numeric: true },
  { id: 'state', header: $localize`Estado`, place: 'main' },
];
/** Heroes have no count of kills. */
const HERO_COLUMNS = COLUMNS.filter((column) => column.id !== 'kills');

const LIST_OPTIONS: readonly ChipOption<PkList>[] = [
  { value: 'asesinos', label: $localize`Asesinos` },
  { value: 'heroes', label: $localize`Héroes` },
];

/** The killers by their kills, or the heroes. */
@Component({
  selector: 'mu-pk-tab',
  imports: [Badge, ClassBadge, GuildTag, RankingBoard, RankingCell, RankingChips, RankingFreshness],
  templateUrl: './pk-tab.html',
  styleUrl: '../ranking-tab.css',
})
export class PkTab {
  protected readonly query = inject(RankingQuery);

  protected readonly killers = computed(() => this.query.pkList() === 'asesinos');
  private readonly params = computed((): ListPkRankingParams => ({
    kind: this.killers() ? 'killers' : 'heroes',
    page: this.query.page(),
    size: RANKING_PAGE_SIZE,
  }));
  protected readonly ranking = listPkRankingResource(this.params);
  protected readonly state = rankingState(this.ranking);
  protected readonly updatedAt = computed(() => updatedAtOf(this.state()));

  protected readonly columns = computed(() => (this.killers() ? COLUMNS : HERO_COLUMNS));
  protected readonly caption = computed(() =>
    this.killers() ? $localize`Ranking de asesinos` : $localize`Ranking de héroes`,
  );
  protected readonly emptyTitle = computed(() =>
    this.killers() ? $localize`Todavía no hay asesinos` : $localize`Todavía no hay héroes`,
  );

  protected readonly rows = computed(() => itemsOf(this.state()));

  protected readonly listOptions = LIST_OPTIONS;
  protected readonly formatNumber = formatNumber;

  protected badgeOf(entry: PkRankEntry): PkStateBadge {
    return PK_STATE_BADGES[entry.state];
  }
}
