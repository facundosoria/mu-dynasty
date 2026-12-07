import { expect, type Page } from '@playwright/test';

/** What the three engines write in the console when a policy blocks something. */
const POLICY_MESSAGE = /Content[- ]Security[- ]Policy|Trusted ?(?:Types?|HTML|Script)/i;

const watched = new WeakMap<Page, string[]>();

/**
 * Starts recording the violations of a page; call it before navigating. It listens to the
 * `securitypolicyviolation` event of every document and to the console.
 */
export async function watchCspViolations(page: Page): Promise<readonly string[]> {
  const found: string[] = [];
  watched.set(page, found);
  page.on('console', (message) => {
    const relevant = ['error', 'warning'].includes(message.type());
    if (relevant && POLICY_MESSAGE.test(message.text())) found.push(message.text());
  });
  page.on('pageerror', (error) => {
    if (POLICY_MESSAGE.test(error.message)) found.push(error.message);
  });
  await page.exposeBinding('__muCspViolation', (_source, violation: string) => {
    found.push(violation);
  });
  // Written as text: the end to end sources are type checked without the DOM.
  await page.addInitScript(`
    document.addEventListener('securitypolicyviolation', (event) => {
      window.__muCspViolation(
        'violation: ' + event.effectiveDirective + ' ' + event.blockedURI + ' at ' + location.pathname
      );
    }, true);
  `);
  return found;
}

/** Fails if the page broke its policy since `watchCspViolations` started to record it. */
export async function expectNoCspViolations(page: Page): Promise<void> {
  const found = watched.get(page);
  if (!found) throw new Error('Call watchCspViolations(page) before navigating');
  // A round trip lets the reports already raised in the page arrive.
  await page.evaluate('new Promise((resolve) => setTimeout(resolve, 0))');
  expect(found).toEqual([]);
}
