import { Injectable } from '@angular/core';
import type { PreloadingStrategy, Route } from '@angular/router';
import { type Observable, of } from 'rxjs';

type Load = () => Observable<unknown>;

function segments(path: string): string[] {
  return (path.split(/[?#]/)[0] ?? '').split('/').filter(Boolean);
}

/** Whether a link to `path` leads into the route. */
function leadsTo(path: string, route: Route): boolean {
  if (route.path === undefined || route.path === '**') return false;
  const wanted = segments(path);
  const own = segments(route.path);
  if (own.length === 0) return wanted.length === 0;
  return own.every((segment, index) =>
    segment.startsWith(':') ? index < wanted.length : segment === wanted[index],
  );
}

/** Loads the code of a route only once someone shows interest in a link to it. */
@Injectable({ providedIn: 'root' })
export class HoverPreloadStrategy implements PreloadingStrategy {
  private readonly waiting = new Map<Route, Load>();

  /** A link to `path` was hovered or came into view. */
  preload(path: string): void;
  /** Called by the router for each route it has not loaded yet. */
  preload(route: Route, load: Load): Observable<unknown>;
  preload(target: string | Route, load?: Load): Observable<unknown> | undefined {
    if (typeof target !== 'string') {
      if (load) this.waiting.set(target, load);
      // Completing at once lets the router go on with its next round.
      return of(null);
    }
    // Over a copy: a load that fails at once goes back into the map.
    for (const [route, pending] of [...this.waiting]) {
      if (!leadsTo(target, route)) continue;
      this.waiting.delete(route);
      pending().subscribe({
        error: () => {
          this.waiting.set(route, pending);
        },
      });
    }
    return undefined;
  }
}
