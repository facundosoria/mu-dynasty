import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { describe, expect, it } from 'vitest';
import { DEFAULT_SCENARIO, SCENARIO_COOKIE, SCENARIO_NAMES } from '../mocks/scenario';

// The panel cannot import the mock server, so its list is compared as text.
const source = readFileSync(
  join(import.meta.dirname, '../src/app/dev/scenario-panel/scenarios.ts'),
  'utf8',
);

describe('scenario panel', () => {
  it('offers the scenarios of the mock server, in the same order', () => {
    const names = [...source.matchAll(/name: '([a-z-]+)'/g)].map((match) => match[1]);

    expect(names).toEqual([...SCENARIO_NAMES]);
  });

  it('uses the same cookie and default', () => {
    expect(source).toContain(`SCENARIO_COOKIE = '${SCENARIO_COOKIE}'`);
    expect(source).toContain(`DEFAULT_SCENARIO = '${DEFAULT_SCENARIO}'`);
  });
});
