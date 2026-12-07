/// <reference lib="dom" />
import { existsSync } from 'node:fs';
import { expect, type Locator, type Page } from '@playwright/test';
import { test } from '../fixtures/scenario';

/**
 * The references are rendered by the Playwright image of the CI (07 §5.5): fonts and
 * antialiasing differ anywhere else. The image keeps its browsers in this folder.
 */
const inReferenceImage = process.platform === 'linux' && existsSync('/ms-playwright');

/**
 * What floats over the page and lands wherever the scroll of the capture leaves it: neither
 * belongs to the section in the picture.
 */
const FLOATING = 'mu-scenario-panel, mu-back-to-top:not([data-force-preview])';

/**
 * The item icons come from the checkout of OpenMU, which the CI has and the container of a
 * developer machine does not mount. Answered here with a 404, both draw the same neutral mark.
 * Call it before navigating.
 */
export async function withoutItemIcons(page: Page): Promise<void> {
  await page.route('**/img/items/**', (route) => route.fulfill({ status: 404, body: '' }));
}

/** A lazy image only loads once it has been near the screen, and fonts load when used. */
async function settle(target: Locator): Promise<void> {
  for (const image of await target.locator('img').all()) {
    await image.scrollIntoViewIfNeeded();
    await expect.poll(() => image.evaluate((node: HTMLImageElement) => node.complete)).toBe(true);
  }
  await target.page().evaluate(() => document.fonts.ready);
}

/**
 * Compares the element with its reference. In the image a missing reference fails; outside it
 * the comparison is left out and the report says so.
 */
export async function expectReference(target: Locator, name: string): Promise<void> {
  if (!inReferenceImage) {
    test.info().annotations.push({
      type: 'visual',
      description: `${name} is only compared in the Playwright container`,
    });
    return;
  }
  await settle(target);
  // Removed rather than hidden: the policy of the page refuses an injected style sheet.
  await target
    .page()
    .locator(FLOATING)
    .evaluateAll((nodes) => {
      for (const node of nodes) node.remove();
    });
  await expect(target).toHaveScreenshot(name);
}
