import type { Page } from '@playwright/test';
import { consoleProblems } from '../fixtures/console';
import { apiRequests, scrollThrough, sectionTitles } from '../fixtures/home-blocks';
import { untilJustBeforeOpening } from '../fixtures/launch';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP } from '../fixtures/shell';
import { measureMotion } from '../perf/long-tasks';

const LIVE_ONLY = /^\/api\/(ranking|events)\//;
const OPEN = 'El servidor ya está abierto';
/** How long before the opening the measure starts, and how long it lasts. */
const LEAD_MS = 1500;
const WINDOW_MS = 4000;

/** Counts the view transitions, and writes down each time the opening is announced. */
async function watchTheOpening(page: Page): Promise<void> {
  await page.addInitScript(`
    window.__muTransitions = 0;
    window.__muAnnounced = 0;
    const start = document.startViewTransition?.bind(document);
    if (start) {
      document.startViewTransition = (update) => {
        window.__muTransitions++;
        return start(update);
      };
    }
    let said = '';
    new MutationObserver(() => {
      const now = document.querySelector('.cdk-live-announcer-element')?.textContent ?? '';
      if (now !== said && now === ${JSON.stringify(OPEN)}) window.__muAnnounced++;
      said = now;
    }).observe(document, { childList: true, subtree: true, characterData: true });
  `);
}

// A trace snapshots the whole page at every action, and would be what is measured.
test.use({ trace: 'off' });

test.describe('opening on screen @w4g', () => {
  test.use({ viewport: DESKTOP });
  // The long tasks are only worth something when nothing else competes for the processor.
  test.describe.configure({ mode: 'serial' });

  for (const reducedMotion of ['no-preference', 'reduce'] as const) {
    for (const reading of ['the hero', 'the questions'] as const) {
      test(`changes the blocks while reading ${reading} (motion: ${reducedMotion})`, async ({
        page,
        scenario,
        browserName,
      }) => {
        test.setTimeout(90_000);
        const problems = consoleProblems(page);
        await page.emulateMedia({ reducedMotion });
        await watchTheOpening(page);
        const requested = apiRequests(page);
        await scenario('launch-imminent');
        await page.goto('/');
        const questions = page.getByRole('heading', { name: 'Preguntas frecuentes' });
        if (reading === 'the questions') {
          await page.locator('.home__faq-room, mu-home-faq').scrollIntoViewIfNeeded();
          await expect(questions).toBeVisible();
          await questions.evaluate((title) => {
            title.scrollIntoView({ block: 'center' });
          });
        }
        const held = page.getByRole('navigation', { name: 'Principal' }).getByRole('link').first();
        await held.focus();
        await untilJustBeforeOpening(page, LEAD_MS);
        expect(requested.filter((path) => LIVE_ONLY.test(path))).toEqual([]);
        const title = page.getByRole('heading', { name: 'Noticias', includeHidden: true });
        const above = reading === 'the questions' ? await title.boundingBox() : null;
        let navigations = 0;
        page.on('load', () => navigations++);

        const measure =
          browserName === 'chromium' ? await measureMotion(page, WINDOW_MS) : undefined;
        // Without a measure there is no window to sit through: the opening is waited for.
        await expect(
          page.locator('mu-hero').getByRole('link', { name: 'Crear cuenta' }),
        ).toBeVisible({ timeout: WINDOW_MS + LEAD_MS });
        await expect(questions).toHaveCount(0);
        await expect(page.locator('.home__ranking-room, mu-home-ranking')).toBeAttached();
        expect(navigations).toBe(0);
        await expect(held).toBeFocused();
        await expect.poll(() => page.evaluate('window.__muAnnounced')).toBe(1);
        const transitions =
          browserName === 'chromium' ? (reducedMotion === 'reduce' ? 0 : 1) : null;
        if (transitions !== null) {
          expect(await page.evaluate('window.__muTransitions')).toBe(transitions);
        }
        if (above) {
          // What is read above what changed stays where it was on the screen.
          const now = (await title.boundingBox())?.y ?? Number.NaN;
          expect(Math.abs(now - above.y)).toBeLessThan(2);
        }
        if (measure) {
          test.info().annotations.push({
            type: 'measure',
            description: `CLS ${measure.layoutShift.toFixed(4)}, long tasks [${measure.longTasks.join(', ')}] ms`,
          });
          // The total: the blocks, the hero, the facts and the notice that leaves.
          expect(measure.layoutShift).toBeLessThan(0.05);
          expect(measure.longTasks).toEqual([]);
        }
        await scrollThrough(page);
        expect(await sectionTitles(page)).toEqual([
          'Qué tiene de especial',
          'Noticias',
          'Ranking',
          'Próximo evento',
          'Sumate a la comunidad',
        ]);
        expect(requested).toContain('/api/ranking/characters');
        expect(await page.evaluate('window.__muAnnounced')).toBe(1);
        expect(problems).toEqual([]);
      });
    }
  }
});
