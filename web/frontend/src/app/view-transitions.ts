import type { ActivatedRouteSnapshot, ViewTransitionInfo } from '@angular/router';

function pathOf(root: ActivatedRouteSnapshot): string {
  const segments: string[] = [];
  for (let route: ActivatedRouteSnapshot | null = root; route; route = route.firstChild) {
    segments.push(...route.url.map(String));
  }
  return segments.join('/');
}

/**
 * A change of the query alone redraws the same page. Fading it would flash what the player is
 * adjusting, and hold the pointer meanwhile, so that transition is skipped.
 */
export function skipSamePageTransition({ transition, from, to }: ViewTransitionInfo): void {
  if (pathOf(from) === pathOf(to)) transition.skipTransition();
}
