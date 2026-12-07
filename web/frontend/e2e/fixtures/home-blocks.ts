import { expect, type Page } from '@playwright/test';
import { buildGameEvent, buildLaunch, buildNextEvent } from '../../src/testing/factories';
import { artLoaded } from './home';
import { settled } from './settled';
import { overflowsSideways } from './shell';

/** The date of the approved design, 46 days before it. */
export const NOW = '2026-11-30T15:00:00Z';

/** What stays on the screen while it scrolls, and would be drawn over a taller capture. */
const PINNED = 'mu-header, mu-bottom-bar';

/**
 * Opens the home page with a fixed date and a stopped clock, so the picture is the same every
 * day: the browser asks for the launch again as it hydrates, and gets this one.
 */
export async function openFrozen(
  page: Page,
  phase: 'pre-launch' | 'live',
  width: number,
): Promise<void> {
  await page.setViewportSize({ width, height: 900 });
  await freezeLaunch(page, phase);
  await page.goto('/', { waitUntil: 'networkidle' });
  await artLoaded(page);
  expect(await overflowsSideways(page)).toBe(false);
}

/** Stops the clock at `NOW` and gives the browser this launch; call it before navigating. */
export async function freezeLaunch(page: Page, phase: 'pre-launch' | 'live'): Promise<void> {
  await page.clock.setFixedTime(new Date(NOW));
  await page.route('**/api/launch', (route) =>
    route.fulfill({
      json: buildLaunch({
        phase,
        confirmed: phase === 'live',
        opensAt: '2027-01-16T00:00:00Z',
        serverTime: NOW,
      }),
    }),
  );
}

export async function unpin(page: Page): Promise<void> {
  await page.locator(PINNED).evaluateAll((nodes) => {
    for (const node of nodes) node.remove();
  });
}

/** The browser is told the server is open, whatever the scenario of the mock says. */
export async function answerLiveLaunch(page: Page): Promise<void> {
  await page.route('**/api/launch', (route) =>
    route.fulfill({
      json: buildLaunch({
        phase: 'live',
        confirmed: true,
        opensAt: '2026-11-26T00:00:00Z',
        serverTime: new Date().toISOString(),
      }),
    }),
  );
}

/** The same event, two hours after `NOW`, so that a picture of it is the same every day. */
export async function answerFixedEvent(page: Page): Promise<void> {
  await page.route('**/api/events/next', (route) =>
    route.fulfill({
      json: buildNextEvent({
        serverTime: NOW,
        event: buildGameEvent({ nextStartsAt: '2026-11-30T17:00:00Z' }),
      }),
    }),
  );
}

/** Collects the paths asked to the API; call it before navigating. */
export function apiRequests(page: Page): string[] {
  const paths: string[] = [];
  page.on('request', (request) => {
    const { pathname } = new URL(request.url());
    if (pathname.startsWith('/api/')) paths.push(pathname);
  });
  return paths;
}

/**
 * Walks the page down to its end, so that every block deferred until it is near the screen
 * arrives, and waits until nothing is still loading.
 */
export async function scrollThrough(page: Page): Promise<void> {
  const step = `(() => {
    window.scrollBy({ top: window.innerHeight * 0.6, behavior: 'instant' });
    return window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 2;
  })()`;
  let atEnd = false;
  for (let steps = 0; !atEnd && steps < 80; steps++) {
    atEnd = await page.evaluate<boolean>(step);
    await settled(page);
  }
  await expect(page.getByRole('main').locator('mu-skeleton')).toHaveCount(0);
}

/** The titles of level two of the content, in the order of the page. */
export function sectionTitles(page: Page): Promise<string[]> {
  return page
    .getByRole('main')
    .getByRole('heading', { level: 2 })
    .evaluateAll((titles) => titles.map((title) => title.textContent.trim()));
}
