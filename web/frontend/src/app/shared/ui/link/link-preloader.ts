import { InjectionToken } from '@angular/core';

export interface LinkPreloader {
  /** Someone showed interest in a link to `path`. */
  preload(path: string): void;
}

/**
 * What to do with that interest. The application connects it to its preloading strategy:
 * `shared/ui` cannot see `core`. Until then it does nothing.
 */
export const LINK_PRELOADER = new InjectionToken<LinkPreloader>('mu.link-preloader', {
  factory: () => ({
    preload: () => undefined,
  }),
});
