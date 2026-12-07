import { type Signal, afterNextRender, computed, inject, signal } from '@angular/core';
import { type Breakpoint, ViewportService, injectIsServer } from '@core';

/**
 * Whether the window is at least as wide as a breakpoint, for long pages that the server
 * renders in their wide layout: there it answers true. The first render in the browser gives
 * that answer too, so a page that is hydrating takes over what the server drew and only then
 * changes it, instead of holding both layouts, with their repeated ids, until the server one
 * is thrown away. Call it in an injection context.
 */
export function injectAtLeast(breakpoint: Breakpoint): Signal<boolean> {
  if (injectIsServer()) return computed(() => true);
  const matches = inject(ViewportService).atLeast(breakpoint);
  const rendered = signal(false);
  afterNextRender(() => {
    rendered.set(true);
  });
  return computed(() => !rendered() || matches());
}
