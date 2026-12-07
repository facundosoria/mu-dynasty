import { InjectionToken } from '@angular/core';

export interface SearchLauncher {
  open(initialQuery?: string): void;
}

/** Lets the layout open the search, which lives in a feature (02-frontend.md §4.4). */
export const SEARCH_LAUNCHER = new InjectionToken<SearchLauncher>('SEARCH_LAUNCHER', {
  // Without a search installed, nothing happens.
  factory: () => ({ open: () => undefined }),
});
