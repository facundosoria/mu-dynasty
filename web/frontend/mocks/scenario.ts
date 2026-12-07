import type { RequestHandler } from 'msw';

/** The fourteen situations the mock server can simulate (02-frontend.md §3.4). */
export const SCENARIO_NAMES = [
  'pre-launch',
  'pre-launch-confirmed',
  'launch-imminent',
  'live',
  'live-offline',
  'maintenance',
  'empty',
  'errors',
  'network-down',
  'slow',
  'registration-closed',
  'launcher',
  'xss',
  'turnstile-fails',
] as const;

export type ScenarioName = (typeof SCENARIO_NAMES)[number];

export const SCENARIO_COOKIE = 'mu_scenario';
export const DEFAULT_SCENARIO: ScenarioName = 'pre-launch';

export interface Scenario {
  readonly name: ScenarioName;
  /** Handlers that take precedence over the shared ones while the scenario is active. */
  readonly handlers: readonly RequestHandler[];
}

export function defineScenario(
  name: ScenarioName,
  handlers: readonly RequestHandler[] = [],
): Scenario {
  return { name, handlers };
}

export function readCookie(header: string | null, name: string): string | null {
  const prefix = `${name}=`;
  const pair = (header ?? '')
    .split(';')
    .map((part) => part.trim())
    .find((part) => part.startsWith(prefix));
  return pair ? pair.slice(prefix.length) : null;
}

function isScenarioName(value: string | null): value is ScenarioName {
  return SCENARIO_NAMES.some((name) => name === value);
}

export function scenarioFromCookie(header: string | null): ScenarioName {
  const value = readCookie(header, SCENARIO_COOKIE);
  return isScenarioName(value) ? value : DEFAULT_SCENARIO;
}

/** The scenario travels with each request, so different ones can be served in parallel. */
export function scenarioFromRequest(request: Request): ScenarioName {
  return scenarioFromCookie(request.headers.get('cookie'));
}
