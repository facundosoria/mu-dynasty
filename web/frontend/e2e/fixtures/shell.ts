import type { Page } from '@playwright/test';

/** The widths the frame of the site is checked at. */
export const PHONE = { width: 390, height: 844 };
export const DESKTOP = { width: 1440, height: 900 };

/** Adds up the layout shifts of the page; call it before navigating. Chromium only. */
export async function watchLayoutShift(page: Page): Promise<() => Promise<number>> {
  // Written as text: the end to end sources are type checked without the DOM.
  await page.addInitScript(`
    window.__muShift = 0;
    new PerformanceObserver((list) => {
      for (const entry of list.getEntries()) {
        if (!entry.hadRecentInput) window.__muShift += entry.value;
      }
    }).observe({ type: 'layout-shift', buffered: true });
  `);
  return () => page.evaluate<number>('window.__muShift');
}

/** Whether something on the page is wider than the screen. */
export function overflowsSideways(page: Page): Promise<boolean> {
  return page.evaluate<boolean>(
    'document.documentElement.scrollWidth > document.documentElement.clientWidth',
  );
}
