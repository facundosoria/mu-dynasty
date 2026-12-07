import { Component, computed, input } from '@angular/core';
import { Skeleton } from '@shared/ui';

export type WikiShape = 'grid' | 'detail' | 'table';

const PIECES: Readonly<Record<WikiShape, number>> = { grid: 8, detail: 3, table: 4 };

/** The shape of a screen of the wiki while its data is on its way. */
@Component({
  selector: 'mu-wiki-skeleton',
  imports: [Skeleton],
  host: { class: 'mu-stack', '[attr.data-shape]': 'shape()' },
  template: `<mu-skeleton class="heading" />
    <div class="pieces">
      @for (piece of pieces(); track piece) {
        <mu-skeleton shape="block" />
      }
    </div>`,
  styleUrl: './wiki-skeleton.css',
})
export class WikiSkeleton {
  readonly shape = input<WikiShape>('grid');
  protected readonly pieces = computed(() =>
    Array.from({ length: PIECES[this.shape()] }, (_, index) => index),
  );
}
