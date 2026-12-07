import { Component, computed, input } from '@angular/core';
import { Skeleton } from '@shared/ui';

/** The shape of `mu-faq-list` while the questions load. */
@Component({
  selector: 'mu-faq-list-skeleton',
  imports: [Skeleton],
  template: `@for (row of rows(); track row) {
    <div class="row"><mu-skeleton /></div>
  }`,
  styleUrl: './faq-list-skeleton.css',
})
export class FaqListSkeleton {
  readonly count = input(5);

  protected readonly rows = computed(() => Array.from({ length: this.count() }, (_, row) => row));
}
