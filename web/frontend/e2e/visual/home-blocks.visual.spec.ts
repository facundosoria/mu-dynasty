import { answerFixedEvent, openFrozen, scrollThrough, unpin } from '../fixtures/home-blocks';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP, PHONE } from '../fixtures/shell';
import { expectReference } from './reference';

test.describe('whole home page @w4g', () => {
  test.use({ timezoneId: 'UTC', contextOptions: { reducedMotion: 'reduce' } });

  for (const phase of ['pre-launch', 'live'] as const) {
    for (const width of [PHONE.width, DESKTOP.width]) {
      test(`${phase} at ${String(width)} px`, async ({ page, scenario }) => {
        await scenario(phase);
        // The next event depends on the hour of the mock: the browser gets always the same.
        await answerFixedEvent(page);
        await openFrozen(page, phase, width);
        await scrollThrough(page);
        await page.waitForLoadState('networkidle');
        await expect(page.getByRole('heading', { name: 'Sumate a la comunidad' })).toBeAttached();
        await unpin(page);

        await expectReference(page.getByRole('main'), `home-whole-${phase}-${String(width)}.png`);
      });
    }
  }
});
