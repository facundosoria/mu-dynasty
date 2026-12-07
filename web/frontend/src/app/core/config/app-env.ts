import { InjectionToken, TransferState, inject, makeStateKey } from '@angular/core';
import { injectIsServer } from '../platform/is-server';

export interface AppEnv {
  readonly apiMode: 'mock' | 'live';
  /** Public origin of the site, for canonical and share addresses. */
  readonly siteOrigin: string;
}

const DEFAULT_SITE_ORIGIN = 'http://localhost:4000';
const SITE_ORIGIN = makeStateKey<string>('mu-site-origin');

/** The server reads the origin from its environment and hands it over to the browser. */
function siteOrigin(): string {
  const state = inject(TransferState);
  if (!injectIsServer()) return state.get(SITE_ORIGIN, DEFAULT_SITE_ORIGIN);
  const origin = process.env['MU_SITE_ORIGIN'] ?? DEFAULT_SITE_ORIGIN;
  state.set(SITE_ORIGIN, origin);
  return origin;
}

export const APP_ENV = new InjectionToken<AppEnv>('APP_ENV', {
  providedIn: 'root',
  factory: () => ({ apiMode: MU_API_MODE, siteOrigin: siteOrigin() }),
});
