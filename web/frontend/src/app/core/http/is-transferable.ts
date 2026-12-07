import type { HttpRequest } from '@angular/common/http';

/** They carry the time and the live state, so the browser asks for them again. */
const LIVE_PATHS = new Set(['/api/launch', '/api/server/status']);

/** Static data too heavy to repeat inside every prerendered page. */
const HEAVY_PATHS = new Set(['/wiki/wiki-data.json']);

/** Whether the response of the server render may be reused by the browser. */
export function isTransferable(request: HttpRequest<unknown>): boolean {
  const { pathname } = new URL(request.url, 'http://relative');
  return !LIVE_PATHS.has(pathname) && !HEAVY_PATHS.has(pathname);
}
