import { http, HttpResponse, type RequestHandler } from 'msw';
import { ContentPageSlug } from '../../src/app/data-access/generated/models/content-page-slug';
import type { FaqItem } from '../../src/app/data-access/models';
import { loadFaq, loadPage } from '../content';
import { scenarioFromRequest } from '../scenario';
import { problemResponse } from './problem';

const SLUGS: readonly string[] = Object.values(ContentPageSlug);

function isPageSlug(slug: string): slug is ContentPageSlug {
  return SLUGS.includes(slug);
}

function questions(request: Request): FaqItem[] {
  if (scenarioFromRequest(request) === 'empty') return [];
  const query = new URL(request.url).searchParams;
  const topic = query.get('topic');
  const featured = query.get('featured');
  return loadFaq().items.filter(
    (item) =>
      (topic === null || item.topic === topic) &&
      (featured === null || String(item.featured) === featured),
  );
}

export const contentHandlers: readonly RequestHandler[] = [
  http.get('*/api/pages/:slug', ({ params, request }) => {
    const slug = String(params['slug']);
    const page = isPageSlug(slug) ? loadPage(slug) : null;
    if (page) return HttpResponse.json(page);
    return problemResponse({
      type: 'https://mudynasty.example/problems/not-found',
      status: 404,
      code: 'not-found',
      title: 'La página no existe',
      instance: new URL(request.url).pathname,
    });
  }),
  http.get('*/api/faq', ({ request }) => HttpResponse.json({ items: questions(request) })),
];
