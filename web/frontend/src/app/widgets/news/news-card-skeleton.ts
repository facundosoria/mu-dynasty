import { Component, computed, input, numberAttribute } from '@angular/core';
import { Skeleton } from '@shared/ui';
import type { NewsCardVariant } from './news-card';

/** The shape of the cards that are still loading, in the same grid they will fill. */
@Component({
  selector: 'mu-news-card-skeleton',
  imports: [Skeleton],
  templateUrl: './news-card-skeleton.html',
  styleUrl: './news-card-skeleton.css',
  host: { '[attr.data-variant]': 'variant()', '[class.mu-grid-auto]': "variant() === 'default'" },
})
export class NewsCardSkeleton {
  readonly count = input(3, { transform: numberAttribute });
  readonly variant = input<NewsCardVariant>('default');

  protected readonly cards = computed(() => Array.from({ length: this.count() }, (_, i) => i));
}
