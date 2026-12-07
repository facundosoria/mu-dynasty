import { Location } from '@angular/common';
import { type Signal, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter, map } from 'rxjs';

export interface NavigationItem {
  readonly path: string;
  readonly label: string;
}

/** The menu of the site, in order. The header and the drawer draw the same one. */
export const MAIN_NAVIGATION: readonly NavigationItem[] = [
  { path: '/', label: $localize`Inicio` },
  { path: '/informacion', label: $localize`Información` },
  { path: '/noticias', label: $localize`Noticias` },
  { path: '/ranking', label: $localize`Ranking` },
  { path: '/wiki', label: $localize`Wiki` },
  { path: '/descargas', label: $localize`Descargas` },
];

/** The path of an address, without its query and its fragment. */
export function pathOf(url: string): string {
  const [path = ''] = url.split(/[?#]/);
  return path === '' ? '/' : path;
}

/** The address of the current page without its fragment. Call it in an injection context. */
export function injectCurrentUrl(): Signal<string> {
  const location = inject(Location);
  const current = (): string => {
    const url = location.path().split('#')[0] ?? '';
    return url.startsWith('/') ? url : `/${url}`;
  };
  return toSignal(
    inject(Router).events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(current),
    ),
    { initialValue: current() },
  );
}
