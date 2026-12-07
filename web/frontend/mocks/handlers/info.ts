import { http, HttpResponse, type RequestHandler } from 'msw';
import { serverInfo } from '../fixtures/info';

export const infoHandlers: readonly RequestHandler[] = [
  http.get('*/api/server/info', () => HttpResponse.json(serverInfo())),
];
