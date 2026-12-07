import { Component, computed, input } from '@angular/core';
import type { NewsCategory } from '@data-access/models';
import { Badge } from '@shared/ui';
import { NEWS_CATEGORY_LABELS, NEWS_CATEGORY_TONES } from './news-categories';

/** The label of a category, with its name in words and its tone. */
@Component({
  selector: 'mu-news-category',
  imports: [Badge],
  template: '<mu-badge [tone]="tone()">{{ label() }}</mu-badge>',
  styles: `
    :host {
      display: inline-block;
    }
  `,
})
export class NewsCategoryBadge {
  readonly category = input.required<NewsCategory>();

  protected readonly label = computed(() => NEWS_CATEGORY_LABELS[this.category()]);
  protected readonly tone = computed(() => NEWS_CATEGORY_TONES[this.category()]);
}
