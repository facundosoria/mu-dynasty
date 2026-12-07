import type { ScenarioName } from '../../mocks/scenario';
import { expect, test } from '../fixtures/scenario';
import { expectReference } from './reference';

/** Each screen with the text that tells that it is ready. */
const SCREENS: readonly (readonly [string, ScenarioName, string, string])[] = [
  ['ranking-characters', 'live', '/ranking', 'Aldara'],
  ['ranking-guilds', 'live', '/ranking?vista=guilds', 'Umbra'],
  ['ranking-pk', 'live', '/ranking?vista=pk', 'Morgath'],
  // Ready once the countdown shows the whole time left, exact with the clock held.
  ['ranking-pre-launch', 'pre-launch', '/ranking', 'Falta para la apertura: 46 días, 0 horas'],
];

/** What stays on the screen while it scrolls, and would be drawn over a taller capture. */
const PINNED = 'mu-header, mu-bottom-bar';

test.describe('ranking screens @w4c', () => {
  test.use({ timezoneId: 'UTC', contextOptions: { reducedMotion: 'reduce' } });

  for (const [name, situation, address, ready] of SCREENS) {
    for (const width of [390, 1440]) {
      test(`${name} matches its reference at ${String(width)} px`, async ({ page, scenario }) => {
        await scenario(situation);
        await page.setViewportSize({ width, height: 900 });
        // Held, the clock of the browser leaves the countdown at what the server says is left.
        if (situation === 'pre-launch') await page.clock.setFixedTime(new Date());
        await page.goto(address, { waitUntil: 'networkidle' });
        const main = page.getByRole('main');
        await expect(main.getByText(ready).filter({ visible: true }).first()).toBeVisible();

        // The content of the page alone: the shell has references of its own.
        await page.locator(PINNED).evaluateAll((nodes) => {
          for (const node of nodes) node.remove();
        });
        await expectReference(main, `${name}-${String(width)}.png`);
      });
    }
  }
});
