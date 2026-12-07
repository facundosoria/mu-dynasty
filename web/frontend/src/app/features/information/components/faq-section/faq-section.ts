import { Component, computed, input, output } from '@angular/core';
import type { Faq } from '@data-access/models';
import {
  AsyncView,
  EmptyState,
  EmptyTemplate,
  Link,
  LoadingTemplate,
  ReadyTemplate,
} from '@shared/ui';
import type { ViewState } from '@shared/util';
import { FaqList, FaqListSkeleton } from '@widgets/content';
import { groupByTopic } from './faq-topics';

@Component({
  selector: 'mu-faq-section',
  imports: [
    AsyncView,
    EmptyState,
    EmptyTemplate,
    FaqList,
    FaqListSkeleton,
    Link,
    LoadingTemplate,
    ReadyTemplate,
  ],
  templateUrl: './faq-section.html',
})
export class FaqSection {
  readonly state = input.required<ViewState<Faq>>();
  /** Unknown while the settings of the site have not answered. */
  readonly discordUrl = input.required<string | null>();
  readonly retry = output();

  /** One name for every topic: a single answer of the whole section is open at a time. */
  protected readonly oneAtATime = 'info-faq';

  protected readonly groups = computed(() => {
    const state = this.state();
    return state.status === 'ready' ? groupByTopic(state.value.items) : [];
  });
}
