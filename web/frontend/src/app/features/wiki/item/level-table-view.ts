import { Component, computed, input, output } from '@angular/core';
import { Table } from '@shared/ui';
import type { LevelRow } from '../domain';
import { levelTableText } from './level-rows';

/**
 * The sixteen levels of an item. A row is chosen with a click, or with Enter on the button
 * of its level, which is what the keyboard reaches.
 */
@Component({
  selector: 'mu-level-table',
  imports: [Table],
  templateUrl: './level-table-view.html',
  styleUrl: './level-table-view.css',
  host: { '(click)': 'pick($event)' },
})
export class LevelTableView {
  readonly rows = input.required<readonly LevelRow[]>();
  readonly level = input.required<number>();
  readonly levelChange = output<number>();

  protected readonly table = computed(() => levelTableText(this.rows()));

  protected pick(event: Event): void {
    const row = (event.target as Element).closest('tr[data-level]');
    const level = row?.getAttribute('data-level');
    if (level) this.levelChange.emit(Number(level));
  }
}
