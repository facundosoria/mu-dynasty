import { openFrozen, unpin } from '../fixtures/home-blocks';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP } from '../fixtures/shell';
import { expectReference } from './reference';

test.describe('home page @w4a', () => {
  test.use({ timezoneId: 'UTC' });

  // The pictures of the whole page are the ones of `home-blocks.visual.spec.ts`.

  test.describe('on the boards of the tablet', () => {
    test.use({ contextOptions: { reducedMotion: 'reduce' } });

    for (const width of [768, 1024]) {
      test(`pre-launch at ${String(width)} px`, async ({ page, scenario }) => {
        await scenario('pre-launch');
        await openFrozen(page, 'pre-launch', width);
        await unpin(page);

        await expectReference(page.locator('.hero'), `home-hero-pre-launch-${String(width)}.png`);
      });
    }
  });

  test('pre-launch at 1440 px with movement, without the art', async ({ page }) => {
    await openFrozen(page, 'pre-launch', DESKTOP.width);
    await expect(page.getByRole('heading', { name: 'Sumate a la comunidad' })).toBeAttached();
    await unpin(page);
    // The entrance is over once nothing of it is still running.
    const entering = `document.querySelector('.hero').getAnimations({ subtree: true })
      .filter((animation) => animation.animationName?.startsWith('mu-')
        && animation.playState !== 'finished').length`;
    await expect.poll(() => page.evaluate<number>(entering)).toBe(0);

    // The art fills the hero and never stands still: it is taken out, and what is left is the
    // content once it has arrived. The screenshot holds the loops that remain at their start.
    await page.locator('mu-hero-scene').evaluateAll((nodes) => {
      for (const node of nodes) node.remove();
    });

    await expectReference(page.locator('.hero'), 'home-hero-motion-1440.png');
  });
});
