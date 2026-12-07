import { Component, ViewEncapsulation, computed, effect, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SeoService, toViewState } from '@core';
import { getContentPageResource } from '@data-access/content';
import type { ContentPageSlug } from '@data-access/models';
import {
  AsyncView,
  type Breadcrumb,
  Breadcrumbs,
  Disclosure,
  Link,
  LoadingTemplate,
  ReadyTemplate,
  RichText,
  Skeleton,
  Toc,
  type TocEntry,
} from '@shared/ui';
import { formatDate } from '@shared/util';
import { injectAtLeast } from '@widgets/content';

/** The one page of the three legal documents. */
@Component({
  selector: 'mu-legal-page',
  imports: [
    AsyncView,
    Breadcrumbs,
    Disclosure,
    Link,
    LoadingTemplate,
    ReadyTemplate,
    RichText,
    RouterLink,
    Skeleton,
    Toc,
  ],
  templateUrl: './legal.page.html',
  styleUrl: './legal.page.css',
  // The headings arrive as HTML: only global selectors, all under the page, reach them.
  encapsulation: ViewEncapsulation.None,
  host: { class: 'mu-container mu-section mu-stack' },
})
export class LegalPage {
  /** Both bound from the data of the route. */
  readonly slug = input.required<ContentPageSlug>();
  readonly heading = input.required<string>();

  protected readonly resource = getContentPageResource(this.slug);
  protected readonly state = toViewState(this.resource);
  protected readonly wide = injectAtLeast('lg');

  protected readonly missing = computed(() => {
    const state = this.state();
    return state.status === 'error' && state.problem.kind === 'not-found';
  });

  private readonly document = computed(() => {
    const state = this.state();
    return state.status === 'ready' ? state.value : null;
  });

  /** Computed, not built in the template: the index watches the page again for each new one. */
  protected readonly index = computed<readonly TocEntry[]>(() =>
    (this.document()?.toc ?? []).map(({ id, text }) => ({ id, label: text })),
  );

  protected readonly updated = computed(() => {
    const document = this.document();
    // A date without a time: reading it in another zone could show the day before.
    return document ? formatDate(document.updatedAt, 'long', 'UTC') : '';
  });

  protected readonly title = computed(() => this.document()?.title ?? this.heading());

  protected readonly crumbs = computed<readonly Breadcrumb[]>(() => [
    { label: $localize`Inicio`, href: '/' },
    { label: this.title(), href: null },
  ]);

  constructor() {
    const seo = inject(SeoService);
    effect(() => {
      if (this.missing()) seo.setNotFound();
    });
  }
}
