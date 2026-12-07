import { http, HttpResponse } from 'msw';
import { defineScenario } from '../scenario';

/** The connection is cut. The Express host closes the socket before MSW runs. */
export const networkDown = defineScenario('network-down', [
  http.all('*/api/*', () => HttpResponse.error()),
]);
