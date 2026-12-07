import type { CDPSession, Page, TestInfo } from '@playwright/test';
import { artLoaded, largestPaint } from '../fixtures/home';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP, watchLayoutShift } from '../fixtures/shell';
import { circle, measureMotion, useMidRangePhone } from './long-tasks';

const DURATION_MS = 10_000;
const PAINT_WINDOW_MS = 5000;
/** The entrance and the first requests are the load, not the movement of the hero. */
const SETTLE_MS = 2000;

// A trace snapshots the whole DOM in the page at every pointer action, so the frames measured
// would be the ones of the test runner. A trace option has to be set for the whole file.
test.use({ trace: 'off' });

/** Printed so that the numbers can be quoted in a report. */
function report(name: string, measure: object, info: TestInfo): void {
  const summary = JSON.stringify(measure);
  console.log(`measureMotion ${name}: ${summary}`);
  info.annotations.push({ type: 'measure', description: summary });
}

const pause = (page: Page, ms: number): Promise<unknown> =>
  page.evaluate(`new Promise((resolve) => setTimeout(resolve, ${String(ms)}))`);

async function open(page: Page): Promise<void> {
  await useMidRangePhone(page);
  await page.goto('/', { waitUntil: 'networkidle' });
  await artLoaded(page);
  await pause(page, SETTLE_MS);
}

interface Paints {
  /** How many times the page painted. */
  count: number;
  totalMs: number;
}

interface TraceEvent {
  readonly name: string;
  readonly ph: string;
  readonly dur?: number;
}

/** The paints of the page during `PAINT_WINDOW_MS`, taken from a trace of the browser. */
async function measurePaints(page: Page, session: CDPSession): Promise<Paints> {
  const events: TraceEvent[] = [];
  const collect = ({ value }: { value: object[] }): void => {
    events.push(...(value as TraceEvent[]));
  };
  session.on('Tracing.dataCollected', collect);
  await session.send('Tracing.start', {
    transferMode: 'ReportEvents',
    traceConfig: { includedCategories: ['devtools.timeline'] },
  });
  await pause(page, PAINT_WINDOW_MS);
  const done = new Promise((resolve) => session.once('Tracing.tracingComplete', resolve));
  await session.send('Tracing.end');
  await done;
  session.off('Tracing.dataCollected', collect);

  const paints = events.filter((event) => event.name === 'Paint' && event.ph === 'X');
  const microseconds = paints.reduce((total, event) => total + (event.dur ?? 0), 0);
  return { count: paints.length, totalMs: Math.round(microseconds / 100) / 10 };
}

/** Stops every animation of the page except the ones inside the elements of `selector`. */
function keepOnly(page: Page, selector: string | null): Promise<number> {
  return page.evaluate<number>(`(() => {
    const kept = ${selector === null ? '[]' : `[...document.querySelectorAll('${selector}')]`};
    let running = 0;
    for (const animation of document.getAnimations()) {
      if (kept.some((node) => node.contains(animation.effect.target))) running++;
      else animation.cancel();
    }
    return running;
  })()`);
}

test.describe('performance of the hero @w4a', () => {
  // Measures are only worth something when nothing else competes for the processor.
  test.describe.configure({ mode: 'serial' });

  // First the checks that a busy machine cannot disturb: a failure skips what follows it.
  test('paints the landscape as its largest paint', async ({ page }) => {
    await open(page);

    expect(await largestPaint(page)).toMatch(/\/img\/hero\/storm-\d+\.(avif|webp)$/);
  });

  test('spends little time repainting the beating logo while it is on screen', async ({ page }) => {
    test.setTimeout(60_000);
    await open(page);
    const session = await page.context().newCDPSession(page);

    const everything = await measurePaints(page, session);
    expect(await keepOnly(page, 'mu-hero mu-logo')).toBeGreaterThan(0);
    const logo = await measurePaints(page, session);
    await keepOnly(page, null);
    const still = await measurePaints(page, session);

    console.log(`paints of the hero: ${JSON.stringify({ everything, logo, still })}`);
    expect(logo.count).toBeGreaterThan(still.count);
    // Its wings are parts of an SVG, painted again at each beat: under a twentieth of the time.
    expect(logo.totalMs).toBeLessThan(PAINT_WINDOW_MS / 20);
  });

  for (const name of ['pre-launch', 'live'] as const) {
    test(`stays on screen on a mid range phone without long tasks (${name})`, async ({
      page,
      scenario,
    }, info) => {
      test.setTimeout(60_000);
      await scenario(name);
      const shift = await watchLayoutShift(page);
      await open(page);
      await expect(page.locator('.hero')).not.toHaveAttribute('data-ambient', 'paused');

      // A phone has no pointer to follow: the hero moves by itself.
      const measure = await measureMotion(page, DURATION_MS);

      report(`phone / (${name})`, { ...measure, loadShift: await shift() }, info);
      expect(await page.evaluate('devicePixelRatio')).toBe(3);
      expect(measure.longTasks).toEqual([]);
      expect(measure.p95FrameMs).toBeLessThanOrEqual(32);
      expect(await shift()).toBeLessThan(0.05);
    });
  }

  test('follows the mouse on a desktop without long tasks', async ({ page }, info) => {
    test.setTimeout(60_000);
    await page.setViewportSize(DESKTOP);
    await page.goto('/', { waitUntil: 'networkidle' });
    await artLoaded(page);
    await pause(page, SETTLE_MS);

    const [measure, moves] = await Promise.all([
      measureMotion(page, DURATION_MS),
      circle(page, '.hero', DURATION_MS),
    ]);

    report('desktop with mouse /', { ...measure, moves }, info);
    expect(await page.locator('.hero').getAttribute('style')).toContain('--px');
    // Its frames are only printed: without a graphics card they measure the software raster.
    expect(measure.longTasks).toEqual([]);
  });
});
