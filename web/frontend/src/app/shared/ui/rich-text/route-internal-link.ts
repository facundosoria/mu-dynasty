import type { Router } from '@angular/router';

const SAME_TAB: readonly (string | null)[] = [null, '', '_self'];

/**
 * Takes a plain click on a link to a page of the site through the router. Anything else, such
 * as another site, a new tab or a download, is left to the browser.
 */
export function routeInternalLink(event: MouseEvent, router: Router): void {
  if (event.defaultPrevented || event.button !== 0) return;
  if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
  const anchor = (event.target as Element).closest('a');
  const href = anchor?.getAttribute('href');
  // `//host` is another site written without a protocol.
  if (!anchor || !href?.startsWith('/') || href.startsWith('//')) return;
  if (anchor.hasAttribute('download') || !SAME_TAB.includes(anchor.getAttribute('target'))) return;
  event.preventDefault();
  void router.navigateByUrl(href);
}
