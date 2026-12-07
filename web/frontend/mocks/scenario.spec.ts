import { describe, expect, it } from 'vitest';
import { defineScenario, readCookie, SCENARIO_NAMES, scenarioFromRequest } from './scenario';
import { SCENARIOS } from './scenarios';

const requestWith = (cookie?: string): Request =>
  new Request('http://localhost/api/launch', cookie ? { headers: { cookie } } : {});

describe('scenarioFromRequest', () => {
  it.each(SCENARIO_NAMES)('reads %s from the mu_scenario cookie', (name) => {
    expect(scenarioFromRequest(requestWith(`theme=dark; mu_scenario=${name}`))).toBe(name);
  });

  it.each([
    ['there is no cookie', undefined],
    ['the value is unknown', 'mu_scenario=moon-landing'],
    ['the value is empty', 'mu_scenario='],
    ['only a cookie with a similar name exists', 'old_mu_scenario=live'],
  ])('falls back to pre-launch when %s', (_case, cookie) => {
    expect(scenarioFromRequest(requestWith(cookie))).toBe('pre-launch');
  });
});

describe('readCookie', () => {
  it('keeps the equals signs of a value', () => {
    expect(readCookie('token=a=b', 'token')).toBe('a=b');
  });
});

describe('scenarios', () => {
  it('registers every name under its own definition', () => {
    expect(SCENARIO_NAMES.map((name) => SCENARIOS[name].name)).toEqual([...SCENARIO_NAMES]);
  });

  it('defines a scenario without handlers of its own', () => {
    expect(defineScenario('live')).toEqual({ name: 'live', handlers: [] });
  });
});
