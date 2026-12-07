import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input, output } from '@angular/core';
import { Button, Disclosure, Pagination, Table } from '@shared/ui';
import { formatNumber } from '@shared/util';
import type { RankingCell } from './ranking-cell';
import { type RankingColumn } from './ranking-cell';

/**
 * One page of a ranking: a table where there is room and a list of cards where there is not,
 * with the pages below.
 */
@Component({
  selector: 'mu-ranking-table',
  imports: [Button, Disclosure, NgTemplateOutlet, Pagination, Table],
  templateUrl: './ranking-table.html',
  styleUrl: './ranking-table.css',
})
export class RankingTable<Row extends { readonly rank: number; readonly name: string }> {
  readonly caption = input.required<string>();
  readonly columns = input.required<readonly RankingColumn[]>();
  readonly rows = input.required<readonly Row[]>();
  readonly page = input.required<number>();
  readonly totalPages = input.required<number>();
  /** The name of the row to point at. */
  readonly highlight = input<string | null>(null);
  /** How to draw the columns other than `rank` and `name`. */
  readonly cell = input.required<RankingCell<Row>>();
  readonly pageChange = output<number>();

  protected readonly formatNumber = formatNumber;

  protected readonly head = computed(() => this.placed('head'));
  protected readonly main = computed(() => this.placed('main'));
  protected readonly more = computed(() => this.placed('more'));
  /** An address can ask for a page after the last one. */
  protected readonly pastTheEnd = computed(() => this.page() > this.totalPages());

  private placed(place: RankingColumn['place']): readonly RankingColumn[] {
    return this.columns().filter((column) => column.place === place);
  }
}
