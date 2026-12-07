import { http } from 'msw';
import { gameServerUnavailable } from '../fixtures/accounts';
import { problemResponse } from '../handlers/problem';
import { defineScenario } from '../scenario';

/** Every read fails with a 500 ProblemDetail, and the creation of an account with a 503. */
export const errors = defineScenario('errors', [
  http.post('*/api/accounts', () => problemResponse(gameServerUnavailable())),
  http.all('*/api/*', ({ request }) =>
    problemResponse({ instance: new URL(request.url).pathname }),
  ),
]);
