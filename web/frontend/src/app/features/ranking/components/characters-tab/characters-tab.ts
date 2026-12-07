import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { LaunchStore } from '@data-access/launch';
import type {
  CharacterRankEntry,
  CharacterRankingPage,
  ListCharacterRankingParams,
} from '@data-access/models';
import { listCharacterRankingResource } from '@data-access/ranking';
import { Button, Toggle } from '@shared/ui';
import { formatNumber } from '@shared/util';
import { CLASS_FAMILY_LABELS, ClassBadge, GuildTag, OnlineDot } from '@widgets/ranking';
import { CLASS_FILTERS, RANKING_PAGE_SIZE, RankingQuery } from '../../ranking-query';
import { rankingState, updatedAtOf } from '../../ranking-state';
import { CharacterSearch } from '../character-search/character-search';
import { type ChipOption, RankingChips } from '../ranking-chips/ranking-chips';
import { RankingBoard } from '../ranking-board/ranking-board';
import { RankingFreshness } from '../ranking-freshness/ranking-freshness';
import { RankingCell, type RankingColumn, SHARED_COLUMNS } from '../ranking-table/ranking-cell';
import { searchedRow } from './searched-row';

const PODIUM_PLACES = 3;

const COLUMNS: readonly RankingColumn[] = [
  SHARED_COLUMNS.place,
  SHARED_COLUMNS.character,
  SHARED_COLUMNS.class,
  { id: 'level', header: $localize`Nivel`, place: 'main', numeric: true },
  { id: 'master', header: $localize`Master`, place: 'more', numeric: true },
  SHARED_COLUMNS.guild,
  { id: 'status', header: $localize`Estado`, place: 'more' },
];

const FAMILY_OPTIONS: readonly ChipOption<(typeof CLASS_FILTERS)[number]>[] = CLASS_FILTERS.map(
  (value) =>
    value === 'todas'
      ? { value, label: $localize`Todas` }
      : { value, label: CLASS_FAMILY_LABELS[value], family: value },
);

/** The characters by level and master level: filters, search, podium and table. */
@Component({
  selector: 'mu-characters-tab',
  imports: [
    Button,
    CharacterSearch,
    ClassBadge,
    GuildTag,
    OnlineDot,
    RankingBoard,
    RankingCell,
    RankingChips,
    RankingFreshness,
    Toggle,
  ],
  templateUrl: './characters-tab.html',
  styleUrls: ['../ranking-tab.css', './characters-tab.css'],
})
export class CharactersTab {
  protected readonly query = inject(RankingQuery);
  private readonly launch = inject(LaunchStore);

  protected readonly family = computed(() => {
    const family = this.query.family();
    return family === 'todas' ? undefined : family;
  });
  private readonly params = computed((): ListCharacterRankingParams => {
    const family = this.family();
    return {
      ...(family && { class: family }),
      // Whoever does not know who is connected ignores it.
      ...(this.query.onlineOnly() && { online: true }),
      page: this.query.page(),
      size: RANKING_PAGE_SIZE,
    };
  });
  protected readonly ranking = listCharacterRankingResource(this.params);
  protected readonly state = rankingState(this.ranking);
  protected readonly updatedAt = computed(() => updatedAtOf(this.state()));

  /** As the last answer said; unknown until the first one. */
  protected readonly onlineKnown = linkedSignal<CharacterRankingPage | undefined, boolean>({
    source: () => (this.ranking.hasValue() ? this.ranking.value() : undefined),
    computation: (page, previous) => page?.onlineKnown ?? previous?.value ?? false,
  });
  private readonly onlineFiltered = computed(() => this.query.onlineOnly() && this.onlineKnown());
  protected readonly filtered = computed(
    () => this.family() !== undefined || this.onlineFiltered(),
  );
  /** Before the opening there is nothing to filter. */
  protected readonly showFilters = computed(
    () => this.launch.phase() === 'live' || this.state().status === 'ready',
  );

  protected readonly board = computed(() => {
    const state = this.state();
    if (state.status !== 'ready') return null;
    const { items, page } = state.value;
    const hasPodium = page === 1 && !this.onlineFiltered();
    const onPodium = (entry: CharacterRankEntry): boolean =>
      hasPodium && entry.rank <= PODIUM_PLACES;
    return {
      podium: items.filter(onPodium),
      rows: items.filter((entry) => !onPodium(entry)),
    };
  });
  protected readonly columns = computed(() =>
    this.onlineKnown() ? COLUMNS : COLUMNS.filter((column) => column.id !== 'status'),
  );

  protected readonly emptyTitle = computed(() =>
    this.filtered()
      ? $localize`Ningún personaje coincide con esos filtros`
      : $localize`Todavía no hay personajes en el ranking`,
  );
  protected readonly familyOptions = FAMILY_OPTIONS;
  protected readonly formatNumber = formatNumber;

  /** Once the page of the searched character is on screen: scroll to it, then let it go. */
  protected readonly searched = searchedRow(
    computed(() => {
      const state = this.state();
      return state.status === 'ready' && !state.refreshing;
    }),
  );
  protected readonly announcement = signal('');

  protected point(entry: CharacterRankEntry): void {
    this.announcement.set(
      $localize`${entry.name}:name: está en el puesto ${formatNumber(entry.rank)}:rank:`,
    );
    this.searched.point(entry.name);
    this.query.showPlace(entry.rank);
  }
}
