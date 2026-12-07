import { Injectable, type WritableSignal, untracked } from '@angular/core';
import { booleanCodec, enumCodec, intCodec, queryParam } from '@core';
import type { ClassFamily } from '@data-access/models';
import { CLASS_FAMILY_LABELS } from '@widgets/ranking';

export const RANKING_PAGE_SIZE = 50;
const LAST_PAGE = 10_000;

export const RANKING_VIEWS = ['personajes', 'guilds', 'pk'] as const;

/** A class family, or all of them; «all» stays out of the URL. */
export type ClassFilter = ClassFamily | 'todas';
export const CLASS_FILTERS: readonly ClassFilter[] = [
  'todas',
  ...(Object.keys(CLASS_FAMILY_LABELS) as ClassFamily[]),
];

export const PK_LISTS = ['asesinos', 'heroes'] as const;
export type PkList = (typeof PK_LISTS)[number];

/**
 * Everything `/ranking` keeps in its URL. The page provides one for all its tabs, so that a
 * change of tab and the return to the first page are seen together.
 */
@Injectable()
export class RankingQuery {
  private readonly viewParam = queryParam('vista', enumCodec(RANKING_VIEWS, 'personajes'));
  private readonly familyParam = queryParam('clase', enumCodec(CLASS_FILTERS, 'todas'));
  private readonly onlineParam = queryParam('online', booleanCodec);
  private readonly pkParam = queryParam('tipo', enumCodec(PK_LISTS, 'asesinos'));
  private readonly pageParam = queryParam('pagina', intCodec(1, LAST_PAGE, 1));

  readonly view = this.viewParam.asReadonly();
  readonly family = this.familyParam.asReadonly();
  readonly onlineOnly = this.onlineParam.asReadonly();
  readonly pkList = this.pkParam.asReadonly();
  readonly page = this.pageParam.asReadonly();

  /** A tab that matches none, from a hand written call, is the first one. */
  showView(view: string): void {
    this.change(this.viewParam, RANKING_VIEWS.find((known) => known === view) ?? 'personajes');
  }

  filterByFamily(family: ClassFilter): void {
    this.change(this.familyParam, family);
  }

  filterByOnline(onlineOnly: boolean): void {
    this.change(this.onlineParam, onlineOnly);
  }

  showPkList(list: PkList): void {
    this.change(this.pkParam, list);
  }

  clearFilters(): void {
    this.filterByFamily('todas');
    this.filterByOnline(false);
  }

  goToPage(page: number): void {
    write(this.pageParam, page);
  }

  /** The page of a searched character: its place is the one without the online filter. */
  showPlace(rank: number): void {
    write(this.onlineParam, false);
    write(this.pageParam, Math.ceil(rank / RANKING_PAGE_SIZE));
  }

  /** Another tab or another filter starts at the first page. */
  private change<T>(param: WritableSignal<T>, value: T): void {
    if (write(param, value)) write(this.pageParam, 1);
  }
}

/** Writes only what changes, and says whether it did. */
function write<T>(param: WritableSignal<T>, value: T): boolean {
  if (untracked(param) === value) return false;
  param.set(value);
  return true;
}
