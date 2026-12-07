import { http, HttpResponse, type RequestHandler } from 'msw';
import { ListNewsQueryParams } from '../../src/app/data-access/generated/schemas/news/news.zod';
import type { FieldError, ListNewsParams } from '../../src/app/data-access/models';
import { buildValidationProblemDetail } from '../../src/testing/factories';
import { newsArticle, newsSummaries, pageOfNews } from '../fixtures/news';
import { scenarioFromRequest } from '../scenario';
import { problemResponse } from './problem';

/** A query value as a number when it is written as one; anything else fails the validation. */
function numberParam(raw: string | null): number | string | undefined {
  if (raw === null) return undefined;
  return /^\d+$/.test(raw) ? Number(raw) : raw;
}

function fieldError(field: string): FieldError {
  return field === 'category'
    ? { field, code: 'format', message: 'Elegí una categoría que exista.' }
    : { field, code: 'range', message: 'Usá un número dentro del rango permitido.' };
}

function listNews(request: Request): Response {
  const url = new URL(request.url);
  const query = ListNewsQueryParams.safeParse({
    category: url.searchParams.get('category') ?? undefined,
    page: numberParam(url.searchParams.get('page')),
    size: numberParam(url.searchParams.get('size')),
  });
  if (!query.success) {
    const fields = new Set(query.error.issues.map((issue) => String(issue.path[0])));
    return problemResponse(
      buildValidationProblemDetail({
        instance: url.pathname,
        errors: [...fields].map(fieldError),
      }),
    );
  }
  const news = scenarioFromRequest(request) === 'empty' ? [] : newsSummaries();
  return HttpResponse.json(pageOfNews(news, query.data as ListNewsParams));
}

export const newsHandlers: readonly RequestHandler[] = [
  http.get('*/api/news', ({ request }) => listNews(request)),
  http.get<{ slug: string }>('*/api/news/:slug', ({ params, request }) => {
    const article = newsArticle(params.slug);
    if (article) return HttpResponse.json(article);
    return problemResponse({
      type: 'https://mudynasty.example/problems/not-found',
      title: 'No encontramos esa noticia',
      status: 404,
      code: 'not-found',
      instance: new URL(request.url).pathname,
    });
  }),
];
