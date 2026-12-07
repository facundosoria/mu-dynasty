import type { ActivatedRouteSnapshot } from '@angular/router';
import { skipSamePageTransition } from './view-transitions';

/** The chain of snapshots of a path, as the router builds it. */
function route(...paths: string[][]): ActivatedRouteSnapshot {
  let chain: unknown = null;
  for (const url of paths.reverse()) chain = { url, firstChild: chain };
  return chain as ActivatedRouteSnapshot;
}

describe('skipSamePageTransition', () => {
  function skipped(from: ActivatedRouteSnapshot, to: ActivatedRouteSnapshot): boolean {
    const transition = { skipTransition: vi.fn() };
    skipSamePageTransition({ transition: transition as unknown as ViewTransition, from, to });
    return transition.skipTransition.mock.calls.length > 0;
  }

  it('skips the transition when only the query changes', () => {
    const page = (): ActivatedRouteSnapshot => route([], ['wiki'], ['items', 'dragon-armor-8-1']);

    expect(skipped(page(), page())).toBe(true);
  });

  it.each([
    [['wiki'], ['ranking']],
    [['wiki'], ['wiki', 'ancient']],
  ])('keeps the transition from %o to %o', (from, to) => {
    expect(skipped(route([], from), route([], to))).toBe(false);
  });
});
