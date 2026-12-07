import { Injectable, type Signal } from '@angular/core';
import { injectMediaQuery } from '@shared/motion';
import { BREAKPOINTS_PX } from '@shared/util';

export type Breakpoint = 'sm' | 'md' | 'lg' | 'xl';

/**
 * Decides what gets rendered at each width; how it looks is a matter for CSS. The server
 * answers false, so it renders the narrow layout.
 */
@Injectable({ providedIn: 'root' })
export class ViewportService {
  private readonly watch = injectMediaQuery();
  private readonly matches = new Map<Breakpoint, Signal<boolean>>();

  /** Not to be called from inside a `computed`: it may create a subscription. */
  atLeast(breakpoint: Breakpoint): Signal<boolean> {
    let match = this.matches.get(breakpoint);
    if (!match) {
      match = this.watch(`(min-width: ${String(BREAKPOINTS_PX[breakpoint])}px)`);
      this.matches.set(breakpoint, match);
    }
    return match;
  }
}
