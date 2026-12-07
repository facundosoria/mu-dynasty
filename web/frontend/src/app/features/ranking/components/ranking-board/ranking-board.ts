import { Component, booleanAttribute, contentChild, input, output } from '@angular/core';
import type { CharacterRankEntry, PageMeta } from '@data-access/models';
import { AsyncView, EmptyTemplate, LoadingTemplate, ReadyTemplate } from '@shared/ui';
import type { ViewState } from '@shared/util';
import { RankingEmpty } from '../ranking-empty/ranking-empty';
import { RankingPodium } from '../ranking-podium/ranking-podium';
import { RankingSkeleton } from '../ranking-skeleton/ranking-skeleton';
import { RankingCell, type RankingColumn } from '../ranking-table/ranking-cell';
import { RankingTable } from '../ranking-table/ranking-table';

/**
 * One list of the ranking in its four states. The tab gives the columns, the rows and how to
 * draw each cell; what there is to do about an empty list is marked `muEmptyAction`.
 */
@Component({
  selector: 'mu-ranking-board',
  imports: [
    AsyncView,
    EmptyTemplate,
    LoadingTemplate,
    RankingEmpty,
    RankingPodium,
    RankingSkeleton,
    RankingTable,
    ReadyTemplate,
  ],
  templateUrl: './ranking-board.html',
  styleUrl: './ranking-board.css',
})
export class RankingBoard<Row extends { readonly rank: number; readonly name: string }> {
  readonly state = input.required<ViewState<PageMeta>>();
  readonly caption = input.required<string>();
  readonly columns = input.required<readonly RankingColumn[]>();
  /** The rows of the table of the page on screen. */
  readonly rows = input.required<readonly Row[]>();
  /** The first places, apart from the table. */
  readonly podium = input<readonly CharacterRankEntry[]>([]);
  /** Whether the skeleton keeps room for a podium. */
  readonly withPodium = input(false, { transform: booleanAttribute });
  readonly highlight = input<string | null>(null);
  readonly emptyTitle = input.required<string>();
  readonly retry = output();
  readonly pageChange = output<number>();

  protected readonly cell = contentChild.required<RankingCell<Row>>(RankingCell);
}
