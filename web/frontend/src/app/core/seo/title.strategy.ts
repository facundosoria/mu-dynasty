import { Injectable, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import {
  type ActivatedRouteSnapshot,
  type RouterStateSnapshot,
  TitleStrategy,
} from '@angular/router';
import { SeoService } from './seo.service';

/** Title of the home page, and of any route without one. */
export const SITE_TITLE = 'MU Dynasty · Reforge';
const SUFFIX = ' · MU Dynasty';

/** The title of a page, as every route writes it. */
export function pageTitle(page: string): string {
  return page + SUFFIX;
}

/** The name of the page within a title written by `pageTitle`. */
export function pageName(title: string): string {
  return title.replace(SUFFIX, '');
}

function deepest(route: ActivatedRouteSnapshot): ActivatedRouteSnapshot {
  return route.firstChild ? deepest(route.firstChild) : route;
}

/**
 * Writes the title of each route, and what its data says of the page: the `description` and,
 * where there is one, the `image`. Both at once, so a page does not drop on hydration what the
 * server wrote.
 */
@Injectable({ providedIn: 'root' })
export class MuTitleStrategy extends TitleStrategy {
  private readonly title = inject(Title);
  private readonly seo = inject(SeoService);

  override updateTitle(snapshot: RouterStateSnapshot): void {
    const page = this.buildTitle(snapshot);
    this.title.setTitle(!page || page === SITE_TITLE ? SITE_TITLE : pageTitle(page));
    const { data } = deepest(snapshot.root);
    const text = (key: string): string | undefined => {
      const value: unknown = data[key];
      return typeof value === 'string' ? value : undefined;
    };
    const description = text('description');
    const image = text('image');
    if (description === undefined) return;
    this.seo.set({ description, ...(image !== undefined && { image }) });
  }
}
