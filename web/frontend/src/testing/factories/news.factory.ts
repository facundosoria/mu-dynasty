import type { NewsArticle, NewsPage, NewsSummary } from '../../app/data-access/models';
import { buildImage, buildLink, buildPageMeta } from './common.factory';
import { factory } from './factory';

export const buildNewsSummary = factory<NewsSummary>(() => ({
  slug: 'anunciamos-la-gran-apertura',
  title: 'Anunciamos la gran apertura',
  category: 'novedades',
  publishedAt: '2026-12-01T15:00:00Z',
  excerpt: 'MU Dynasty · Reforge abre sus puertas en enero. Te contamos qué vas a encontrar.',
  cover: buildImage(),
  featured: true,
}));

export const buildNewsPage = factory<NewsPage>(() => ({
  ...buildPageMeta(),
  items: [buildNewsSummary()],
}));

export const buildNewsArticle = factory<NewsArticle>(() => ({
  ...buildNewsSummary(),
  readingMinutes: 3,
  bodyHtml: '<p>El servidor abre en enero.</p>',
  callToAction: buildLink({ label: 'Pre-registrarme' }),
  related: [],
}));
