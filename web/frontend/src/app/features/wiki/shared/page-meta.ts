import { effect, inject, untracked, type Signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { NavigationEnd, Router } from '@angular/router';
import { SeoService, pageTitle } from '@core';
import { filter, map } from 'rxjs';

export interface PageMeta {
  readonly title: string;
  readonly description: string;
  /** The canonical path of the page. */
  readonly path: string;
}

/**
 * Describes a page whose title and description come from the data: once the data is there,
 * and again after every navigation, which resets them.
 */
export function describePage(meta: Signal<PageMeta | null>): void {
  const title = inject(Title);
  const seo = inject(SeoService);
  const navigation = toSignal(
    inject(Router).events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map((event) => event.id),
    ),
    { initialValue: 0 },
  );
  effect(() => {
    navigation();
    const page = meta();
    if (!page) return;
    untracked(() => {
      title.setTitle(pageTitle(page.title));
      seo.set({ description: page.description, canonical: page.path });
    });
  });
}

/** Moves an address that names its page otherwise to the canonical path, keeping the query. */
export function followCanonicalPath(elsewhere: Signal<string | null>): void {
  const router = inject(Router);
  effect(() => {
    const path = elsewhere();
    if (!path) return;
    untracked(() => {
      void router.navigate([path], { queryParamsHandling: 'preserve', replaceUrl: true });
    });
  });
}

/** Answers 404, and asks not to be indexed, once the page turns out not to exist. */
export function answerNotFound(missing: Signal<boolean>): void {
  const seo = inject(SeoService);
  effect(() => {
    if (!missing()) return;
    untracked(() => {
      seo.setNotFound();
    });
  });
}
