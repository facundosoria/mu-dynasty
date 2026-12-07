import {
  DOCUMENT,
  DestroyRef,
  type EnvironmentProviders,
  inject,
  provideAppInitializer,
} from '@angular/core';
import { Router } from '@angular/router';
import { SEARCH_LAUNCHER, injectIsServer } from '@core';

/** A `/` typed inside one of these is text. */
const FIELDS = 'input, select, textarea, [contenteditable]:not([contenteditable="false"])';
/** In the wiki `/` focuses the search of the catalog. */
const WIKI = /^\/wiki(?=$|[/?#])/;

/** Whether the key asks for the search: Ctrl+K or ⌘K anywhere, `/` outside fields and wiki. */
export function asksForSearch(event: KeyboardEvent, url: string): boolean {
  if (event.defaultPrevented || event.isComposing || event.repeat || event.altKey) return false;
  if (event.ctrlKey || event.metaKey) return !event.shiftKey && event.key.toLowerCase() === 'k';
  // Shift is not looked at: on many keyboards `/` is typed with it.
  if (event.key !== '/' || WIKI.test(url)) return false;
  const target = event.target as Partial<Element> | null;
  return !target?.closest?.(FIELDS);
}

/** The keyboard shortcuts of the search, listening from the start of the browser application. */
export function provideSearchShortcut(): EnvironmentProviders {
  return provideAppInitializer(() => {
    if (injectIsServer()) return;
    const document = inject(DOCUMENT);
    const router = inject(Router);
    const launcher = inject(SEARCH_LAUNCHER);
    const listener = (event: KeyboardEvent): void => {
      if (!asksForSearch(event, router.url)) return;
      // The browser has its own search on both keys.
      event.preventDefault();
      launcher.open();
    };
    document.addEventListener('keydown', listener);
    inject(DestroyRef).onDestroy(() => {
      document.removeEventListener('keydown', listener);
    });
  });
}
