import { TestBed } from '@angular/core/testing';
import type { Route } from '@angular/router';
import { of, throwError } from 'rxjs';
import { HoverPreloadStrategy } from './hover-preload.strategy';
import { SEARCH_LAUNCHER } from './search-launcher';

function register(route: Route, result = of(null)) {
  const strategy = TestBed.inject(HoverPreloadStrategy);
  const load = vi.fn(() => result);
  strategy.preload(route, load).subscribe();
  return { strategy, load };
}

describe('HoverPreloadStrategy', () => {
  it('does not load a route by itself', () => {
    expect(register({ path: 'ranking' }).load).not.toHaveBeenCalled();
  });

  it.each(['/ranking', 'ranking?tab=guilds', '/ranking/detail#a'])(
    'loads the route a link to %s leads into, once',
    (link) => {
      const { strategy, load } = register({ path: 'ranking' });

      strategy.preload(link);
      strategy.preload(link);

      expect(load).toHaveBeenCalledTimes(1);
    },
  );

  it.each([
    [{ path: 'ranking' }, '/noticias'],
    [{ path: '' }, '/noticias'],
    [{ path: '**' }, '/noticias'],
    [{ path: 'items/:slug' }, '/items'],
    [{}, '/'],
  ])('leaves %o alone for %s', (route, link) => {
    const { strategy, load } = register(route);

    strategy.preload(link);

    expect(load).not.toHaveBeenCalled();
  });

  it.each([
    [{ path: '' }, '/'],
    [{ path: 'items/:slug' }, '/items/sword'],
  ])('matches %o with %s', (route, link) => {
    const { strategy, load } = register(route);

    strategy.preload(link);

    expect(load).toHaveBeenCalled();
  });

  it('tries again after a failed load', () => {
    const { strategy, load } = register(
      { path: 'wiki' },
      throwError(() => new Error('offline')),
    );

    strategy.preload('/wiki');
    strategy.preload('/wiki');

    expect(load).toHaveBeenCalledTimes(2);
  });
});

describe('SEARCH_LAUNCHER', () => {
  it('does nothing while no search is installed', () => {
    expect(() => {
      TestBed.inject(SEARCH_LAUNCHER).open('sword');
    }).not.toThrow();
  });
});
