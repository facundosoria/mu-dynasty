import { Directive, TemplateRef, inject, input } from '@angular/core';

export interface RankingColumn<Id extends string = string> {
  readonly id: Id;
  readonly header: string;
  /**
   * Where the column goes in the card of a narrow screen: its first line, the data always in
   * sight or the ones under «Más datos».
   */
  readonly place: 'head' | 'main' | 'more';
  /** The cell that names its row in the table. */
  readonly rowHeader?: boolean;
  readonly numeric?: boolean;
}

/** The columns that mean the same in more than one ranking. */
export const SHARED_COLUMNS = {
  place: { id: 'rank', header: $localize`Puesto`, place: 'head' },
  character: { id: 'name', header: $localize`Personaje`, place: 'head', rowHeader: true },
  class: { id: 'class', header: $localize`Clase`, place: 'main' },
  guild: { id: 'guild', header: $localize`Guild`, place: 'more' },
} satisfies Record<string, RankingColumn>;

export interface RankingCellContext<Row> {
  readonly $implicit: Row;
  readonly column: string;
}

/** The content of a cell, written once for the table and the cards. */
@Directive({ selector: 'ng-template[muRankingCell]' })
export class RankingCell<Row> {
  /** Only read by the type checker. */
  readonly muRankingCell = input.required<readonly Row[]>();
  readonly template = inject<TemplateRef<RankingCellContext<Row>>>(TemplateRef);

  static ngTemplateContextGuard<Row>(
    directive: RankingCell<Row>,
    context: unknown,
  ): context is RankingCellContext<Row> {
    return directive instanceof RankingCell && context !== null;
  }
}
