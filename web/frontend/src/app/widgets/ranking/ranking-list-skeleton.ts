import { Component, computed, input, numberAttribute } from '@angular/core';
import { Skeleton } from '@shared/ui';

/** The rows of `mu-ranking-list` while they load. */
@Component({
  selector: 'mu-ranking-list-skeleton',
  imports: [Skeleton],
  template: `<div class="list">
    @for (row of rows(); track row) {
      <div class="row"><mu-skeleton /></div>
    }
  </div>`,
  styleUrl: './ranking-list.css',
  host: { 'aria-hidden': 'true' },
})
export class RankingListSkeleton {
  readonly count = input(5, { transform: numberAttribute });

  protected readonly rows = computed(() => Array.from({ length: this.count() }, (_, row) => row));
}
