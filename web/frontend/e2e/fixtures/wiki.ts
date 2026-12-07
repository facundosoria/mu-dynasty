import type { Locator, Page } from '@playwright/test';
import { expect } from './scenario';

export const DRAGON_ARMOR = '/wiki/items/dragon-armor-8-1';

/** The six screens of the wiki. */
export const WIKI_SCREENS = [
  { name: 'catalog', path: '/wiki' },
  { name: 'item', path: `${DRAGON_ARMOR}?nivel=11&exc=true` },
  { name: 'comparator', path: '/wiki/sets' },
  { name: 'set', path: '/wiki/sets/dragon-1?nivel=13' },
  { name: 'ancient', path: '/wiki/ancient' },
  { name: 'refinement', path: '/wiki/refinamiento' },
] as const;

/**
 * Waits until the prerendered screen runs. Angular marks with `ngb` the elements with
 * listeners that it has not hydrated yet; `d0` is the deferred block of the page, while the
 * later ones are the groups of the catalog that wait to be seen.
 */
export async function whenHydrated(page: Page): Promise<void> {
  await expect(page.locator('mu-wiki-gate mu-async-view')).toHaveAttribute('aria-busy', 'false');
  await expect(page.locator('mu-wiki-screen [ngb="d0"]')).toHaveCount(0);
}

/**
 * The WebKit of Playwright on Windows crashes now and then (`Target crashed`) when the
 * application changes page under a view transition, so the journeys that change page run
 * without it there. Call it before navigating.
 */
export async function avoidWebKitTransitionCrash(page: Page, browserName: string): Promise<void> {
  if (browserName === 'webkit' && process.platform === 'win32') {
    await page.addInitScript('delete Document.prototype.startViewTransition');
  }
}

export async function openWikiScreen(page: Page, path: string): Promise<void> {
  await page.goto(path, { waitUntil: 'networkidle' });
  await whenHydrated(page);
}

export function levelSlider(page: Page): Locator {
  return page.getByRole('slider', { name: 'Nivel del item' });
}

export function statValues(page: Page): Locator {
  return page.getByRole('list', { name: 'Stats' }).locator('mu-stat .value');
}
