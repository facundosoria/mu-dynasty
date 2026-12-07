import { inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import type { ResolveFn } from '@angular/router';
import { injectIsServer, pageName } from '@core';
import { WikiDataStore } from '@data-access/wiki';

/** Asks for the data of the wiki. The server render waits for it; the browser goes on. */
export const loadWikiData: ResolveFn<boolean> = () => {
  const loading = inject(WikiDataStore).ensureLoaded();
  return injectIsServer() ? loading.then(() => true) : true;
};

/**
 * The title of a page named by its data. While the data is on its way, the page keeps the
 * title it has, which on the first load is the prerendered one.
 */
export function titleFromData(
  name: (slug: string, wiki: InstanceType<typeof WikiDataStore>) => string | null,
): ResolveFn<string> {
  return (route) => {
    const title = inject(Title);
    const found = name(route.paramMap.get('slug') ?? '', inject(WikiDataStore));
    return found ?? pageName(title.getTitle());
  };
}
