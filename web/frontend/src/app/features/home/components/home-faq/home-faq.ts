import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { keepServerValue, toViewState } from '@core';
import { listFaqResource } from '@data-access/content';
import type { Faq, ListFaqParams } from '@data-access/models';
import { AsyncView, LoadingTemplate, ReadyTemplate } from '@shared/ui/async-view';
import { Link, PreloadOnIntent } from '@shared/ui/link';
import { SectionHeader } from '@shared/ui/section-header';
import { FaqList, FaqListSkeleton } from '@widgets/content';
import { hidesWithoutContent } from '../hides-without-content';

export const HOME_FAQ_LIMIT = 5;

/** The featured questions, before the opening. Without them there is no block at all. */
@Component({
  selector: 'mu-home-faq',
  imports: [
    AsyncView,
    FaqList,
    FaqListSkeleton,
    Link,
    LoadingTemplate,
    PreloadOnIntent,
    ReadyTemplate,
    RouterLink,
    SectionHeader,
  ],
  templateUrl: './home-faq.html',
  styleUrls: ['../home-block.css', './home-faq.css'],
})
export class HomeFaq {
  protected readonly limit = HOME_FAQ_LIMIT;

  private readonly params = signal<ListFaqParams>({ featured: true });
  protected readonly faq = keepServerValue<Faq>('mu-home-faq', (defaultValue) =>
    listFaqResource(this.params, defaultValue ? { defaultValue } : undefined),
  );
  protected readonly state = toViewState(this.faq, { isEmpty: ({ items }) => items.length === 0 });
  protected readonly shown = hidesWithoutContent(this.state, 'The home page left out its FAQ');
  protected readonly questions = computed(() => {
    const state = this.state();
    return state.status === 'ready' ? state.value.items.slice(0, HOME_FAQ_LIMIT) : [];
  });
}
