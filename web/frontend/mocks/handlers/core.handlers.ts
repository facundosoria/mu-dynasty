import { http, HttpResponse, type RequestHandler } from 'msw';
import { launchFor, serverFacts, serverStatusFor, siteSettingsFor } from '../fixtures/core';
import { readCookie, scenarioFromRequest } from '../scenario';

/** Remembers when the countdown of `launch-imminent` ends for one browser session. */
export const LAUNCH_COOKIE = 'mu_launch_at';
export const IMMINENT_MS = 20_000;
/** After this the cookie expires and the countdown can be watched again. */
const LAUNCH_COOKIE_MAX_AGE_S = 120;

interface Clock {
  readonly now: number;
  /** When the imminent launch happens for the session that sent the request. */
  readonly imminentAt: number;
  readonly isNewSession: boolean;
}

function clockOf(request: Request): Clock {
  const now = Date.now();
  const stored = Number(readCookie(request.headers.get('cookie'), LAUNCH_COOKIE) ?? Number.NaN);
  const isNewSession = !Number.isFinite(stored);
  return { now, imminentAt: isNewSession ? now + IMMINENT_MS : stored, isNewSession };
}

export const coreHandlers: readonly RequestHandler[] = [
  http.get('*/api/launch', ({ request }) => {
    const scenario = scenarioFromRequest(request);
    const clock = clockOf(request);
    const headers = new Headers();
    if (scenario === 'launch-imminent' && clock.isNewSession) {
      headers.append(
        'Set-Cookie',
        `${LAUNCH_COOKIE}=${String(clock.imminentAt)}; Path=/; Max-Age=${String(LAUNCH_COOKIE_MAX_AGE_S)}; SameSite=Lax`,
      );
    }
    return HttpResponse.json(launchFor(scenario, clock), { headers });
  }),
  http.get('*/api/site', ({ request }) =>
    HttpResponse.json(siteSettingsFor(scenarioFromRequest(request))),
  ),
  http.get('*/api/server/status', ({ request }) =>
    HttpResponse.json(serverStatusFor(scenarioFromRequest(request), clockOf(request))),
  ),
  http.get('*/api/server/facts', () => HttpResponse.json(serverFacts())),
];
