import { http, type RequestHandler } from 'msw';
import { getAccountsMock } from '../generated/accounts/accounts.msw';
import { getContentMock } from '../generated/content/content.msw';
import { getDownloadsMock } from '../generated/downloads/downloads.msw';
import { getEventsMock } from '../generated/events/events.msw';
import { getNewsMock } from '../generated/news/news.msw';
import { getRankingMock } from '../generated/ranking/ranking.msw';
import { getServerMock } from '../generated/server/server.msw';
import { getSiteMock } from '../generated/site/site.msw';
import type { ScenarioName } from '../scenario';
import { SCENARIOS } from '../scenarios';
import { createAccountHandlers } from './accounts';
import { contentHandlers } from './content';
import { coreHandlers } from './core.handlers';
import { downloadHandlers } from './downloads';
import { eventHandlers } from './events';
import { infoHandlers } from './info';
import { newsHandlers } from './news';
import { rankingHandlers } from './ranking';
import { withLatency } from './with-latency';

/** Answers nothing, so the request falls through to the next handler after the delay. */
const latency = http.all(
  '*/api/*',
  withLatency(() => undefined),
);

/**
 * The handlers of a scenario, in the order MSW tries them: the scenario's own, the hand written
 * ones and the ones Orval generates from the examples of the contract.
 */
export function handlersFor(scenario: ScenarioName): RequestHandler[] {
  return [
    latency,
    ...SCENARIOS[scenario].handlers,
    ...coreHandlers,
    ...createAccountHandlers(),
    ...newsHandlers,
    ...rankingHandlers,
    ...contentHandlers,
    ...downloadHandlers,
    ...eventHandlers,
    ...infoHandlers,
    ...getAccountsMock(),
    ...getContentMock(),
    ...getDownloadsMock(),
    ...getEventsMock(),
    ...getNewsMock(),
    ...getRankingMock(),
    ...getServerMock(),
    ...getSiteMock(),
  ];
}
