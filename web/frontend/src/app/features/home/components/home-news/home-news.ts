import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { keepServerValue, toViewState } from '@core';
import type { ListNewsParams, NewsPage } from '@data-access/models';
import { listNewsResource } from '@data-access/news';
import { SiteStore } from '@data-access/site';
import { AsyncView, EmptyTemplate, LoadingTemplate, ReadyTemplate } from '@shared/ui/async-view';
import { EmptyState } from '@shared/ui/empty-state';
import { Link, PreloadOnIntent } from '@shared/ui/link';
import { SectionHeader } from '@shared/ui/section-header';
import { NewsCard, NewsCardSkeleton } from '@widgets/news';

export const HOME_NEWS_COUNT = 3;

/** The latest news on the home page. It asks for them when it is created. */
@Component({
  selector: 'mu-home-news',
  imports: [
    AsyncView,
    EmptyState,
    EmptyTemplate,
    Link,
    LoadingTemplate,
    NewsCard,
    NewsCardSkeleton,
    PreloadOnIntent,
    ReadyTemplate,
    RouterLink,
    SectionHeader,
  ],
  templateUrl: './home-news.html',
  styleUrls: ['../home-block.css', './home-news.css'],
})
export class HomeNews {
  private readonly site = inject(SiteStore);

  protected readonly count = HOME_NEWS_COUNT;
  protected readonly discordUrl = computed(() => this.site.community()?.discordUrl ?? null);

  private readonly params = signal<ListNewsParams>({ page: 1, size: HOME_NEWS_COUNT });
  protected readonly news = keepServerValue<NewsPage>('mu-home-news', (defaultValue) =>
    listNewsResource(this.params, defaultValue ? { defaultValue } : undefined),
  );
  protected readonly state = toViewState(this.news, { isEmpty: (page) => page.items.length === 0 });
}
