import { expect, test } from '../fixtures/scenario';
import { circle, measureMotion, useMidRangePhone } from './long-tasks';

const DURATION_MS = 5000;
const SCENE = '#movimiento [muparallaxscene]';

// A trace snapshots the whole DOM in the page at every pointer action, so the frames measured
// would be the ones of the test runner. A trace option has to be set for the whole file.
test.use({ trace: 'off' });

test.describe('motion engine performance @w2b', () => {
  // Measures are only worth something when nothing else competes for the processor.
  test.describe.configure({ mode: 'serial' });

  test('notices a long task and a slow frame', async ({ page }) => {
    await page.goto('/_kit', { waitUntil: 'networkidle' });

    const [measure] = await Promise.all([
      measureMotion(page, 1000),
      page.evaluate(`new Promise((resolve) => setTimeout(() => {
        const end = performance.now() + 120;
        while (performance.now() < end);
        resolve();
      }, 200))`),
    ]);

    expect(measure.longTasks.length).toBeGreaterThan(0);
    expect(Math.max(...measure.longTasks)).toBeGreaterThanOrEqual(120);
  });

  test('moves the parallax on a mid range phone without long tasks', async ({ page }, info) => {
    await useMidRangePhone(page);
    await page.goto('/_kit#movimiento', { waitUntil: 'networkidle' });
    await page.locator(SCENE).scrollIntoViewIfNeeded();
    await expect(page.locator(SCENE)).not.toHaveAttribute('data-ambient', 'paused');
    // What the page does while it loads is not the motion engine's budget.
    await page.evaluate('new Promise((resolve) => setTimeout(resolve, 1000))');

    const [measure, moves] = await Promise.all([
      measureMotion(page, DURATION_MS),
      circle(page, SCENE, DURATION_MS),
    ]);

    // Printed so that the numbers can be quoted in a report.
    const summary = JSON.stringify({ ...measure, moves });
    console.log(`measureMotion /_kit#movimiento: ${summary}`);
    await info.attach('measure', { body: summary, contentType: 'application/json' });
    expect(await page.evaluate('devicePixelRatio')).toBe(3);
    // The scene did follow the pointer while it was measured.
    expect(await page.locator(SCENE).getAttribute('style')).toContain('--px');
    expect(measure.longTasks).toEqual([]);
    expect(measure.p95FrameMs).toBeLessThanOrEqual(32);
  });
});
