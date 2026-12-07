import { Component, computed, inject, linkedSignal } from '@angular/core';
import { enumCodec, queryParam, toViewState } from '@core';
import type { ListNewsParams, NewsPage, NewsSummary } from '@data-access/models';
import { listNewsResource } from '@data-access/news';
import { SiteStore } from '@data-access/site';
import {
  Alert,
  AsyncView,
  Button,
  EmptyState,
  EmptyTemplate,
  LoadMore,
  LoadingTemplate,
  ReadyTemplate,
} from '@shared/ui';
import { type ViewState, formatNumber } from '@shared/util';
import { NewsCard, NewsCardSkeleton } from '@widgets/news';
import {
  NEWS_FILTERS,
  NewsFilter,
  type NewsFilterValue,
} from './components/news-filter/news-filter';
import { appendPage, splitFeatured } from './news-pages';

export const NEWS_PAGE_SIZE = 12;

/** What has arrived for one filter, page after page. */
interface Loaded {
  readonly filter: NewsFilterValue;
  readonly items: readonly NewsSummary[];
  readonly firstPage: readonly NewsSummary[];
  readonly page: number;
  readonly totalPages: number;
}

function nothingFor(filter: NewsFilterValue): Loaded {
  return { filter, items: [], firstPage: [], page: 0, totalPages: 0 };
}

function withPage(loaded: Loaded, page: NewsPage): Loaded {
  const isFirst = page.page === 1;
  return {
    filter: loaded.filter,
    items: appendPage(isFirst ? [] : loaded.items, page),
    firstPage: isFirst ? page.items : loaded.firstPage,
    page: page.page,
    totalPages: page.totalPages,
  };
}

/** `/noticias`: the featured note, the rest in a grid and «Cargar más». */
@Component({
  selector: 'mu-news-list-page',
  imports: [
    Alert,
    AsyncView,
    Button,
    EmptyState,
    EmptyTemplate,
    LoadMore,
    LoadingTemplate,
    NewsCard,
    NewsCardSkeleton,
    NewsFilter,
    ReadyTemplate,
  ],
  templateUrl: './news-list.page.html',
  styleUrl: './news-list.page.css',
  host: { class: 'mu-container mu-section mu-stack' },
})
export class NewsListPage {
  protected readonly site = inject(SiteStore);
  protected readonly filter = queryParam<NewsFilterValue>(
    'categoria',
    enumCodec(NEWS_FILTERS, 'todas'),
  );
  /** The page asked for. It stays out of the URL; another filter starts over. */
  private readonly page = linkedSignal({ source: this.filter, computation: () => 1 });

  private readonly params = computed((): ListNewsParams => {
    const filter = this.filter();
    const category = filter === 'todas' ? {} : { category: filter };
    return { ...category, page: this.page(), size: NEWS_PAGE_SIZE };
  });
  protected readonly news = listNewsResource(this.params);
  private readonly request = toViewState(this.news, { isEmpty: (page) => page.totalItems === 0 });

  private readonly loaded = linkedSignal<
    { filter: NewsFilterValue; latest: NewsPage | undefined },
    Loaded
  >({
    source: () => ({
      filter: this.filter(),
      latest: this.news.hasValue() ? this.news.value() : undefined,
    }),
    computation: ({ filter, latest }, previous) => {
      const kept = previous?.value.filter === filter ? previous.value : nothingFor(filter);
      return latest ? withPage(kept, latest) : kept;
    },
  });

  /** Past the first page, what is on screen stays whatever happens to the next request. */
  protected readonly state = computed((): ViewState<Loaded> => {
    const request = this.request();
    const loaded = this.loaded();
    if (request.status === 'ready') {
      return { status: 'ready', value: loaded, refreshing: request.refreshing };
    }
    if (this.page() > 1) {
      return { status: 'ready', value: loaded, refreshing: request.status === 'loading' };
    }
    return request;
  });

  protected readonly listing = computed(() => {
    const { filter, items, firstPage } = this.loaded();
    const featured = filter === 'todas' ? splitFeatured(firstPage).featured : null;
    return { featured, rest: items.filter((note) => note.slug !== featured?.slug) };
  });
  protected readonly count = computed(() => this.loaded().items.length);

  protected readonly moreFailed = computed(() => {
    const { status } = this.request();
    return this.page() > 1 && (status === 'error' || status === 'offline');
  });
  protected readonly hasMore = computed(
    () => !this.moreFailed() && this.loaded().page < this.loaded().totalPages,
  );

  protected readonly moreLabel = $localize`Cargar más noticias`;
  protected readonly announceMore = (added: number): string =>
    added === 1
      ? $localize`Se cargó 1 noticia más`
      : $localize`Se cargaron ${formatNumber(added)}:added: noticias más`;

  protected loadMore(): void {
    this.page.set(this.loaded().page + 1);
  }

  protected retry(): void {
    this.news.reload();
  }
}
