import type { Page } from '@playwright/test';
import type { ScenarioName } from '../../mocks/scenario';
import { openSitePage, seeEverything, SITE_PAGES } from '../fixtures/pages';
import { expect, test } from '../fixtures/scenario';
import { overflowsSideways } from '../fixtures/shell';
import { expectReference, withoutItemIcons } from './reference';

const WIDTHS = [360, 390, 768, 1024, 1440, 1920] as const;
const STATE_WIDTHS = [390, 1440] as const;
/**
 * The wiki is photographed on a screen tall enough not to scroll: what it keeps fixed to the
 * bottom would land in the middle of the picture, over its content.
 */
const TALL = 3600;
const heightFor = (path: string): number => (path.startsWith('/wiki') ? TALL : 900);

/**
 * What stays on the screen while it scrolls, and would be drawn over a taller capture; the
 * notice above the page, whose height would decide on which fraction of a pixel the content
 * starts; and the calendar of events, which is ordered and counted from the time of the run.
 */
const LEFT_OUT = 'mu-announcement-bar, mu-header, mu-bottom-bar, mu-events-section';

/** The content of the page alone: the frame of the site has references of its own. */
async function photograph(page: Page, name: string, part = 'main'): Promise<void> {
  await page.locator(LEFT_OUT).evaluateAll((nodes) => {
    for (const node of nodes) node.remove();
  });
  await expectReference(page.locator(part), `${name}.png`);
}

test.describe('matrix of the pages @w7a', () => {
  test.use({ timezoneId: 'UTC', contextOptions: { reducedMotion: 'reduce' } });
  test.beforeEach(({ page }) => withoutItemIcons(page));

  for (const target of SITE_PAGES) {
    for (const width of WIDTHS) {
      test(`${target.name} fits and matches at ${String(width)} px`, async ({ page, scenario }) => {
        await scenario(target.scenario);
        await page.setViewportSize({ width, height: heightFor(target.path) });
        // Held, so that what counts from the time of the server stays the same. The home page
        // fixes its own.
        if (!target.phase) await page.clock.setFixedTime(new Date());

        await openSitePage(page, target);

        expect(await overflowsSideways(page)).toBe(false);
        await photograph(page, `${target.name}-${String(width)}`, target.part);
      });
    }
  }
});

/** The pages that ask for data, with the situations in which each has a state to show. */
const WITH_DATA: readonly (readonly [string, string, readonly ('empty' | 'errors')[]])[] = [
  ['information', '/informacion', ['empty', 'errors']],
  ['news', '/noticias', ['empty', 'errors']],
  ['note', '/noticias/como-se-refina-en-mu-dynasty', ['errors']],
  ['ranking', '/ranking', ['empty', 'errors']],
  ['downloads', '/descargas', ['errors']],
  ['register', '/registro', ['errors']],
  ['privacy', '/legal/privacidad', ['errors']],
];

/** What a link of the application does: the router moves, and no document is asked for. */
async function navigateInside(page: Page, url: string): Promise<void> {
  await page.evaluate(
    `history.pushState({}, '', '${url}'); dispatchEvent(new PopStateEvent('popstate'));`,
  );
}

async function openState(
  page: Page,
  choose: (name: ScenarioName) => Promise<void>,
  path: string,
  state: 'empty' | 'errors',
): Promise<void> {
  await choose(state);
  await page.goto(path, { waitUntil: 'networkidle' });
  const shown = state === 'errors' ? 'mu-error-state' : 'mu-empty-state';
  await expect(page.getByRole('main').locator(shown).first()).toBeAttached();
  await seeEverything(page);
}

test.describe('matrix of the states @w7a', () => {
  test.use({ timezoneId: 'UTC', contextOptions: { reducedMotion: 'reduce' } });
  test.beforeEach(({ page }) => withoutItemIcons(page));

  for (const width of STATE_WIDTHS) {
    const at = String(width);

    for (const [name, path, states] of WITH_DATA) {
      for (const state of states) {
        const label = state === 'errors' ? 'error' : 'empty';
        test(`${name} ${label} at ${at} px`, async ({ page, scenario }) => {
          await page.setViewportSize({ width, height: 900 });

          await openState(page, scenario, path, state);

          expect(await overflowsSideways(page)).toBe(false);
          await photograph(page, `${name}-${label}-${at}`);
        });
      }

      // The registration loads its own document, whose data the server has already asked for.
      if (path === '/registro') continue;
      test(`${name} loading at ${at} px`, async ({ page, scenario }) => {
        await scenario('live');
        await page.setViewportSize({ width, height: 900 });
        await page.goto('/no-existe', { waitUntil: 'networkidle' });
        // Never answered: the page stays waiting.
        await page.route('**/api/**', () => undefined);

        await navigateInside(page, path);

        await expect(page.getByRole('main').locator('[aria-busy="true"]').first()).toBeAttached();
        await expect(page.getByRole('heading', { level: 1 })).toHaveCount(1);
        expect(await overflowsSideways(page)).toBe(false);
        await photograph(page, `${name}-loading-${at}`);
      });
    }

    test(`catalog of the wiki without results at ${at} px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      await page.goto('/wiki?q=zzzz', { waitUntil: 'networkidle' });
      await expect(page.locator('mu-empty-state')).toBeVisible();

      expect(await overflowsSideways(page)).toBe(false);
      await photograph(page, `wiki-empty-${at}`);
    });

    for (const [label, answer] of [
      ['loading', 'never'],
      ['error', 'abort'],
    ] as const) {
      test(`ancient sets ${label} at ${at} px`, async ({ page }) => {
        await page.setViewportSize({ width, height: 900 });
        await page.route('**/wiki/wiki-data.json', (route) =>
          answer === 'abort' ? route.abort() : undefined,
        );

        if (answer === 'abort') {
          await page.goto('/wiki/ancient');
        } else {
          // The prerendered page carries its content: only the router shows the wait.
          await page.goto('/no-existe', { waitUntil: 'networkidle' });
          await navigateInside(page, '/wiki/ancient');
        }

        const shown = answer === 'abort' ? 'mu-error-state' : '[aria-busy="true"]';
        await expect(page.getByRole('main').locator(shown).first()).toBeAttached();
        expect(await overflowsSideways(page)).toBe(false);
        await photograph(page, `wiki-ancient-${label}-${at}`);
      });
    }
  }
});
