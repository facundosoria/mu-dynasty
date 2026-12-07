import type { Page } from '@playwright/test';

/** A task above this blocks input long enough to be noticed. */
const LONG_TASK_MS = 50;
const PHONE = { width: 390, height: 844 };

export interface MotionMeasure {
  /** Duration in ms of each task of more than 50 ms. */
  longTasks: number[];
  /** 95th percentile of the time between frames. */
  p95FrameMs: number;
  /** Cumulative layout shift inside the window. */
  layoutShift: number;
}

/**
 * Watches the page for `durationMs` and returns the long tasks and the slow frames. Drive
 * the page at the same time (pointer, scroll). Chromium only.
 */
export async function measureMotion(page: Page, durationMs: number): Promise<MotionMeasure> {
  // Written as text: the end to end sources are type checked without the DOM.
  return page.evaluate<MotionMeasure>(`new Promise((resolve) => {
    const tasks = [];
    const shifts = [];
    const frames = [];
    const watch = (type, into) => {
      const observer = new PerformanceObserver((list) => into.push(...list.getEntries()));
      observer.observe({ type });
      return () => {
        into.push(...observer.takeRecords());
        observer.disconnect();
      };
    };
    const stop = [watch('longtask', tasks), watch('layout-shift', shifts)];
    let first;
    let last;
    const finish = () => {
      for (const end of stop) end();
      frames.sort((a, b) => a - b);
      resolve({
        longTasks: tasks.map((task) => task.duration).filter((ms) => ms > ${String(LONG_TASK_MS)}),
        p95FrameMs: frames[Math.ceil(frames.length * 0.95) - 1],
        layoutShift: shifts
          .filter((shift) => !shift.hadRecentInput)
          .reduce((total, shift) => total + shift.value, 0),
      });
    };
    const frame = (now) => {
      if (last !== undefined) frames.push(now - last);
      first ??= now;
      last = now;
      if (now - first < ${String(durationMs)}) requestAnimationFrame(frame);
      else finish();
    };
    requestAnimationFrame(frame);
  })`);
}

/**
 * Applies the "mid range phone" profile: CPU ×4, 390 × 844, DPR 3. Chromium only, as the
 * CPU throttling needs the DevTools protocol. The pointer stays a mouse, so that what a
 * mouse drives can be measured too.
 */
export async function useMidRangePhone(page: Page): Promise<void> {
  await page.setViewportSize(PHONE);
  const session = await page.context().newCDPSession(page);
  await session.send('Emulation.setDeviceMetricsOverride', {
    ...PHONE,
    deviceScaleFactor: 3,
    mobile: true,
  });
  await session.send('Emulation.setCPUThrottlingRate', { rate: 4 });
}

/** Draws circles over the element with the mouse until the time is over. */
export async function circle(page: Page, selector: string, durationMs: number): Promise<number> {
  const box = await page.locator(selector).boundingBox();
  if (!box) throw new Error('The scene is not on screen');
  const end = Date.now() + durationMs;
  let moves = 0;
  while (Date.now() < end) {
    const angle = moves / 8;
    await page.mouse.move(
      box.x + box.width * (0.5 + 0.45 * Math.cos(angle)),
      box.y + box.height * (0.5 + 0.45 * Math.sin(angle)),
    );
    moves++;
  }
  return moves;
}
