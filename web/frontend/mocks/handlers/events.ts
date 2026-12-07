import { http, HttpResponse, type RequestHandler } from 'msw';
import { eventScheduleFor, nextEventFor } from '../fixtures/events';
import { scenarioFromRequest } from '../scenario';

export const eventHandlers: readonly RequestHandler[] = [
  http.get('*/api/events', ({ request }) =>
    HttpResponse.json(eventScheduleFor(scenarioFromRequest(request), Date.now())),
  ),
  http.get('*/api/events/next', ({ request }) =>
    HttpResponse.json(nextEventFor(scenarioFromRequest(request), Date.now())),
  ),
];
