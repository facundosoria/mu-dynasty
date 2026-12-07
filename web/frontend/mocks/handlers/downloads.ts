import { http, HttpResponse, type RequestHandler } from 'msw';
import { clientManifest, downloadsFor } from '../fixtures/downloads';
import { scenarioFromRequest } from '../scenario';
import { problemResponse } from './problem';

export const downloadHandlers: readonly RequestHandler[] = [
  http.get('*/api/downloads', ({ request }) =>
    HttpResponse.json(downloadsFor(scenarioFromRequest(request))),
  ),
  // The contract: 404 while the site has no launcher.
  http.get('*/api/client/manifest', ({ request }) => {
    if (scenarioFromRequest(request) === 'launcher') return HttpResponse.json(clientManifest());
    return problemResponse({
      type: 'https://mudynasty.example/problems/not-found',
      title: 'No encontramos lo que buscás',
      status: 404,
      code: 'not-found',
      instance: '/api/client/manifest',
    });
  }),
];
