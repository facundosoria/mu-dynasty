import { Component, input, output } from '@angular/core';
import type { NewsCategory } from '@data-access/models';
import { Chip } from '@shared/ui';
import { NEWS_CATEGORY_LABELS } from '@widgets/news';

/** A category, or all of them. */
export type NewsFilterValue = NewsCategory | 'todas';

export const NEWS_FILTERS: readonly NewsFilterValue[] = [
  'todas',
  ...(Object.keys(NEWS_CATEGORY_LABELS) as NewsCategory[]),
];

/** The chips that choose a category: exactly one is on. */
@Component({
  selector: 'mu-news-filter',
  imports: [Chip],
  templateUrl: './news-filter.html',
  styleUrl: './news-filter.css',
  host: { role: 'group', '[attr.aria-label]': 'label' },
})
export class NewsFilter {
  readonly selected = input.required<NewsFilterValue>();
  readonly choose = output<NewsFilterValue>();

  protected readonly label = $localize`Filtrar por categoría`;
  protected readonly options = NEWS_FILTERS.map((value) => ({
    value,
    label: value === 'todas' ? $localize`Todas` : NEWS_CATEGORY_LABELS[value],
  }));

  protected press(option: NewsFilterValue, chip: Chip): void {
    // A chip switches itself off when pressed again; this group always keeps one on.
    chip.selected.set(true);
    if (option !== this.selected()) this.choose.emit(option);
  }
}
