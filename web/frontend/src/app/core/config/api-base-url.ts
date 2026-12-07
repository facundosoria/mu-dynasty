import { InjectionToken } from '@angular/core';
import { injectIsServer } from '../platform/is-server';

const DEFAULT_API_ORIGIN = 'http://127.0.0.1:4010';

/** What goes in front of `/api`: nothing in the browser, the internal address on the server. */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => (injectIsServer() ? (process.env['MU_API_ORIGIN'] ?? DEFAULT_API_ORIGIN) : ''),
});
