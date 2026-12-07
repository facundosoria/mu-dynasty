import { RenderMode, type ServerRoute } from '@angular/ssr';
import { itemPrerenderParams, setPrerenderParams } from '@features/wiki';
import { DEV_ROUTES } from './dev.routes';

/** `MU_PRERENDER_LIMIT` cuts the lists for quick builds; without it every page is built. */
const wikiItemParams = () => itemPrerenderParams(process.env['MU_PRERENDER_LIMIT']);
const wikiSetParams = () => setPrerenderParams(process.env['MU_PRERENDER_LIMIT']);

/** Only what depends on data versioned in the repository is prerendered (ADR 0015). */
export const SERVER_ROUTES: ServerRoute[] = [
  { path: 'wiki', renderMode: RenderMode.Prerender },
  {
    path: 'wiki/items/:slug',
    renderMode: RenderMode.Prerender,
    getPrerenderParams: wikiItemParams,
  },
  { path: 'wiki/sets', renderMode: RenderMode.Prerender },
  { path: 'wiki/sets/:slug', renderMode: RenderMode.Prerender, getPrerenderParams: wikiSetParams },
  { path: 'wiki/ancient', renderMode: RenderMode.Prerender },
  { path: 'wiki/refinamiento', renderMode: RenderMode.Prerender },
  // The development pages, `/_kit` among them, render in the browser.
  ...DEV_ROUTES.map(({ path = '' }): ServerRoute => ({ path, renderMode: RenderMode.Client })),
  { path: '**', renderMode: RenderMode.Server },
];
