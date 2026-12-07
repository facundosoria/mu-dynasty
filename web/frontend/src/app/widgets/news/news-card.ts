import { Component, computed, input } from '@angular/core';
import type { NewsSummary } from '@data-access/models';
import { Card } from '@shared/ui';
import { formatDate } from '@shared/util';
import { NewsCategoryBadge } from './news-category';
import { NewsCover } from './news-cover';

export type NewsCardVariant = 'default' | 'featured' | 'compact';

/** A news card. All of it links to /noticias/:slug. */
@Component({
  selector: 'mu-news-card',
  imports: [Card, NewsCategoryBadge, NewsCover],
  templateUrl: './news-card.html',
  styleUrl: './news-card.css',
  host: { '[attr.data-variant]': 'variant()' },
})
export class NewsCard {
  readonly article = input.required<NewsSummary>();
  readonly variant = input<NewsCardVariant>('default');
  /** Level of the title: 2 in a listing of its own, 3 inside a section with an h2. */
  readonly headingLevel = input<2 | 3>(3);

  protected readonly href = computed(() => `/noticias/${this.article().slug}`);
  protected readonly date = computed(() => formatDate(this.article().publishedAt, 'long'));
}
