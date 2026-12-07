import { Component, computed, effect, inject, input, untracked } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { Router, RouterLink } from '@angular/router';
import { APP_ENV, SeoService, pageTitle, toViewState } from '@core';
import type { NewsArticle } from '@data-access/models';
import { getNewsArticleResource } from '@data-access/news';
import {
  AsyncView,
  Breadcrumbs,
  type Breadcrumb,
  Button,
  Link,
  LoadingTemplate,
  PreloadOnIntent,
  ReadyTemplate,
  RichText,
  SectionHeader,
  Skeleton,
} from '@shared/ui';
import { formatDate } from '@shared/util';
import { NewsCard, NewsCategoryBadge, NewsCover } from '@widgets/news';
import { NewsShare } from './components/news-share/news-share';

/** The slug of the contract; anything else is not asked to the API. */
const SLUG = /^[a-z0-9]+(?:-[a-z0-9]+)*$/;

function structuredData(article: NewsArticle, images: readonly string[]): object {
  return {
    '@context': 'https://schema.org',
    '@type': 'NewsArticle',
    headline: article.title,
    datePublished: article.publishedAt,
    ...(images.length > 0 && { image: images }),
    description: article.excerpt,
    publisher: { '@type': 'Organization', name: 'MU Dynasty' },
  };
}

/** `/noticias/:slug`: one note, its share actions and others like it. */
@Component({
  selector: 'mu-news-article-page',
  imports: [
    AsyncView,
    Breadcrumbs,
    Button,
    Link,
    LoadingTemplate,
    NewsCard,
    NewsCategoryBadge,
    NewsCover,
    NewsShare,
    PreloadOnIntent,
    ReadyTemplate,
    RichText,
    RouterLink,
    SectionHeader,
    Skeleton,
  ],
  templateUrl: './news-article.page.html',
  styleUrl: './news-article.page.css',
  host: { class: 'mu-container mu-section mu-stack' },
})
export class NewsArticlePage {
  readonly slug = input.required<string>();

  private readonly router = inject(Router);
  private readonly seo = inject(SeoService);
  private readonly title = inject(Title);
  private readonly env = inject(APP_ENV);

  private readonly requested = computed(() => (SLUG.test(this.slug()) ? this.slug() : undefined));
  protected readonly article = getNewsArticleResource(this.requested);
  protected readonly state = toViewState(this.article);

  protected readonly missing = computed(() => {
    const state = this.state();
    return (
      this.requested() === undefined ||
      (state.status === 'error' && state.problem.kind === 'not-found')
    );
  });

  /** The note on screen, or null while there is none to show. */
  protected readonly note = computed(() => {
    const state = this.state();
    return !this.missing() && state.status === 'ready' ? state.value : null;
  });
  protected readonly heading = computed(() => {
    if (this.missing()) return $localize`Esta página se perdió en la niebla`;
    return this.note()?.title ?? $localize`Noticia`;
  });

  private readonly path = computed(() => `/noticias/${this.slug()}`);
  protected readonly canonical = computed(() => new URL(this.path(), this.env.siteOrigin).href);

  protected readonly formatDate = formatDate;

  constructor() {
    effect(() => {
      const state = this.state();
      if (this.missing()) {
        untracked(() => {
          this.describeMissing();
        });
      } else if (state.status === 'ready') {
        untracked(() => {
          this.describe(state.value);
        });
      }
    });
  }

  protected breadcrumbs(article: NewsArticle): readonly Breadcrumb[] {
    return [
      { label: $localize`Inicio`, href: '/' },
      { label: $localize`Noticias`, href: '/noticias' },
      { label: article.title, href: null },
    ];
  }

  /** A path of the site as the router takes it, with its query and fragment. */
  protected internal(href: string) {
    return href.startsWith('/') && !href.startsWith('//') ? this.router.parseUrl(href) : null;
  }

  private describe(article: NewsArticle): void {
    const cover = article.cover?.src;
    const images = cover ? [new URL(cover, this.env.siteOrigin).href] : [];
    this.title.setTitle(pageTitle(article.title));
    this.seo.set({
      description: article.excerpt,
      ...(cover && { image: cover }),
      canonical: this.path(),
      jsonLd: structuredData(article, images),
    });
  }

  private describeMissing(): void {
    this.title.setTitle(pageTitle($localize`Noticia no encontrada`));
    this.seo.set({ description: $localize`Esa noticia no existe o se quitó.` });
    this.seo.setNotFound();
  }
}
