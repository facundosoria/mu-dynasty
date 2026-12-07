import type { ScenarioName } from '../../mocks/scenario';
import { expectNoA11yViolations } from '../fixtures/axe';
import { seeEverything, SITE_PAGES, unfold } from '../fixtures/pages';
import { fakeTurnstile } from '../fixtures/register';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP, PHONE } from '../fixtures/shell';

const SCENARIOS: readonly ScenarioName[] = ['pre-launch', 'live', 'empty', 'errors'];

test.describe('accessibility of every page @w7a', () => {
  // At rest: a section that is half revealed would be judged for its contrast.
  test.use({ contextOptions: { reducedMotion: 'reduce' } });

  for (const size of [PHONE, DESKTOP]) {
    for (const name of SCENARIOS) {
      // The two phases of the home page are one address: the scenario already tells them apart.
      for (const target of SITE_PAGES.filter((page) => page.name !== 'home-live')) {
        test(`${target.name} in ${name} at ${String(size.width)} px`, async ({
          page,
          scenario,
        }) => {
          // The whole page is walked and judged: with the machine loaded it takes a while.
          test.slow();
          await scenario(name);
          await page.setViewportSize(size);
          await fakeTurnstile(page);
          await page.goto(target.path, { waitUntil: 'networkidle' });
          await expect(page.getByRole('heading', { level: 1 })).toHaveCount(1);
          await seeEverything(page);
          await unfold(page);
          await expect(page.getByRole('main').locator('[aria-busy="true"]')).toHaveCount(0);

          await expectNoA11yViolations(page);
        });
      }
    }
  }
});
