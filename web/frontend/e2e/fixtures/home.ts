import { expect, type Page } from '@playwright/test';

// The code of the pages is written as text: these sources are type checked without the DOM.

/** The source of the image or the element that made the largest paint. Chromium only. */
export function largestPaint(page: Page): Promise<string> {
  return page.evaluate<string>(`new Promise((resolve) => {
    new PerformanceObserver((list, observer) => {
      const last = list.getEntries().at(-1);
      observer.disconnect();
      resolve(last.url || last.element?.tagName || '');
    }).observe({ type: 'largest-contentful-paint', buffered: true });
  })`);
}

interface Box {
  readonly x: number;
  readonly y: number;
  readonly width: number;
  readonly height: number;
}

export interface SceneBoxes {
  /** The area the art fills: the hero on a desktop, its top below that. */
  readonly art: Box;
  /** The box with the proportion of the landscape. */
  readonly scene: Box;
  /** The layer of the wings on it. */
  readonly wings: Box;
}

/** Where the art of the hero is, to check that the wings stay on the elf. */
export function sceneBoxes(page: Page): Promise<SceneBoxes> {
  return page.evaluate<SceneBoxes>(`(() => {
    const box = (selector) => {
      const { x, y, width, height } = document.querySelector(selector).getBoundingClientRect();
      return { x, y, width, height };
    };
    const wings = document.querySelector('.hero__texture').parentElement;
    const { x, y, width, height } = wings.getBoundingClientRect();
    const layer = document.querySelector('.hero__texture');
    return {
      art: box('mu-hero-scene'),
      scene: { x, y, width, height },
      wings: {
        x: x + layer.offsetLeft,
        y: y + layer.offsetTop,
        width: layer.offsetWidth,
        height: layer.offsetHeight,
      },
    };
  })()`);
}

/**
 * Waits until the art of the hero has arrived. Polled from the test: the policy of the page
 * refuses the evaluation `waitForFunction` would repeat inside it.
 */
export async function artLoaded(page: Page): Promise<void> {
  const arrived = `(() => {
    const images = [...document.querySelectorAll('mu-hero-scene img')];
    return images.length === 3 && images.every((image) => image.complete && image.naturalWidth > 0);
  })()`;
  await expect.poll(() => page.evaluate<boolean>(arrived)).toBe(true);
}
