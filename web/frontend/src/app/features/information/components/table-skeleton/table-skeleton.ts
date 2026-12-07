import { Component, computed, input } from '@angular/core';
import { Skeleton } from '@shared/ui';

/** The shape of a table that is loading. */
@Component({
  selector: 'mu-table-skeleton',
  imports: [Skeleton],
  template: `@for (row of lines(); track row) {
    <div class="row"><mu-skeleton /></div>
  }`,
  styleUrl: './table-skeleton.css',
})
export class TableSkeleton {
  readonly rows = input.required<number>();

  protected readonly lines = computed(() => Array.from({ length: this.rows() }, (_, row) => row));
}
