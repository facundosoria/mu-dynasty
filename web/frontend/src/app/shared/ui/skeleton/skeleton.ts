import { Component, computed, input, numberAttribute } from '@angular/core';

export type SkeletonShape = 'text' | 'block' | 'circle';

/**
 * The shape of what is still loading. Whoever uses it sizes it from its own style sheet with
 * `--skeleton-inline-size` and `--skeleton-block-size`.
 */
@Component({
  selector: 'mu-skeleton',
  templateUrl: './skeleton.html',
  styleUrl: './skeleton.css',
  host: { '[attr.data-shape]': 'shape()', 'aria-hidden': 'true' },
})
export class Skeleton {
  readonly shape = input<SkeletonShape>('text');
  /** How many lines of text. */
  readonly lines = input(1, { transform: numberAttribute });

  protected readonly pieces = computed(() => {
    const count = this.shape() === 'text' ? Math.max(1, this.lines()) : 1;
    return Array.from({ length: count }, (_, index) => index);
  });
}
