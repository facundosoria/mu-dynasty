import type { Page } from '@playwright/test';

/** The browser reports every failed request by itself; those are the scenario, not a defect. */
const NETWORK_NOISE = 'Failed to load resource';

/** Collects the errors and warnings of the page; call it before navigating. */
export function consoleProblems(page: Page): string[] {
  const problems: string[] = [];
  page.on('console', (message) => {
    const relevant = ['error', 'warning'].includes(message.type());
    if (relevant && !message.text().includes(NETWORK_NOISE)) problems.push(message.text());
  });
  page.on('pageerror', (error) => problems.push(error.message));
  return problems;
}
