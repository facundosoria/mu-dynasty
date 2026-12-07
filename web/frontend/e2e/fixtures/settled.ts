import type { Page } from '@playwright/test';

/**
 * Waits until the page has drawn and has nothing left for an idle moment: the deferred blocks
 * that hydrate then, and the scroll of the router, have had their turn. For what should NOT
 * happen, which leaves nothing else to wait for.
 */
export async function settled(page: Page): Promise<void> {
  // Written as text: the end to end sources are type checked without the DOM.
  await page.evaluate(`new Promise((resolve) => {
    const idle = window.requestIdleCallback ?? ((run) => setTimeout(run));
    const frame = window.requestAnimationFrame;
    frame(() => frame(() => idle(() => frame(() => idle(() => resolve())))));
  })`);
}
