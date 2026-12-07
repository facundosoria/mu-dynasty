import type { Page } from '@playwright/test';
import { LAUNCH_COOKIE } from '../../mocks/handlers/core.handlers';
import { expect } from './scenario';

/**
 * Waits, in the scenario `launch-imminent`, until the countdown of this session is `leadMs`
 * from its end; call it once the page has loaded.
 */
export async function untilJustBeforeOpening(page: Page, leadMs: number): Promise<void> {
  const opening = async (): Promise<number> => {
    const cookies = await page.context().cookies();
    return Number(cookies.find((cookie) => cookie.name === LAUNCH_COOKIE)?.value ?? 0);
  };
  // The mock gives the session its opening with the first launch the browser asks for.
  await expect.poll(opening).toBeGreaterThan(Date.now() + leadMs);
  const from = (await opening()) - leadMs;
  await expect
    .poll(() => Date.now(), { intervals: [50], timeout: 30_000 })
    .toBeGreaterThanOrEqual(from);
}
