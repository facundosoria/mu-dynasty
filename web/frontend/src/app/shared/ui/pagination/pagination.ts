import { Component, computed, input, output } from '@angular/core';
import { formatNumber } from '@shared/util';
import { QuietButtonStyles } from '../toggle/quiet-button-styles';
import { pageItems } from './page-items';
import { ControlStyles } from '../field/control-styles';
import { Icon } from '../icon/icon';

@Component({
  selector: 'mu-pagination',
  imports: [Icon],
  templateUrl: './pagination.html',
  styleUrl: './pagination.css',
})
export class Pagination {
  readonly page = input.required<number>();
  readonly totalPages = input.required<number>();
  readonly label = input.required<string>();
  readonly pageChange = output<number>();

  protected readonly items = computed(() => pageItems(this.page(), this.totalPages()));
  protected readonly format = (page: number): string => formatNumber(page);

  constructor() {
    ControlStyles.load();
    QuietButtonStyles.load();
  }

  protected name(page: number): string {
    return $localize`Página ${this.format(page)}:page:`;
  }

  protected go(page: number): void {
    if (page >= 1 && page <= this.totalPages() && page !== this.page()) this.pageChange.emit(page);
  }
}
