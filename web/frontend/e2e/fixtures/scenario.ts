import { test as base } from '@playwright/test';
import { SCENARIO_COOKIE, type ScenarioName } from '../../mocks/scenario';

interface ScenarioFixtures {
  /** Chooses the situation the mock server simulates; call it before navigating. */
  scenario: (name: ScenarioName) => Promise<void>;
}

export const test = base.extend<ScenarioFixtures>({
  scenario: async ({ context, baseURL }, use) => {
    await use(async (name) => {
      if (!baseURL) throw new Error('The scenario cookie needs a baseURL');
      // Cookies ignore ports, so the mock server receives it too.
      await context.addCookies([{ name: SCENARIO_COOKIE, value: name, url: baseURL }]);
    });
  },
});

export { expect } from '@playwright/test';
