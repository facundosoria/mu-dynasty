import { expectNoA11yViolations } from '../fixtures/axe';
import { answerLiveLaunch, scrollThrough } from '../fixtures/home-blocks';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP, PHONE } from '../fixtures/shell';

/** The situations of the mock, and whether the browser is told the server is open. */
const CASES = [
  ['pre-launch', false],
  ['live', false],
  ['empty', false],
  ['empty', true],
  ['errors', false],
  ['errors', true],
] as const;

test.describe('whole home page @w4g', () => {
  for (const [name, opened] of CASES) {
    for (const viewport of [PHONE, DESKTOP]) {
      const title = `${name}${opened ? ', open' : ''}`;
      test(`has no violations at ${String(viewport.width)} px (${title})`, async ({
        page,
        scenario,
      }) => {
        await scenario(name);
        if (opened) await answerLiveLaunch(page);
        await page.setViewportSize(viewport);
        // Still, so that no entrance is judged half way through.
        await page.emulateMedia({ reducedMotion: 'reduce' });

        await page.goto('/', { waitUntil: 'networkidle' });
        await scrollThrough(page);

        await expect(page.getByRole('heading', { level: 1 })).toHaveCount(1);
        await expectNoA11yViolations(page);
      });
    }
  }
});
