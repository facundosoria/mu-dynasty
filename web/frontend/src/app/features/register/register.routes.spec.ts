import { TestBed } from '@angular/core/testing';
import { PageService } from '@core';
import routes, { ownDocument } from './register.routes';

function enter(loaded: string | null, url: string) {
  const page = { loadedPath: () => loaded, load: vi.fn() };
  TestBed.configureTestingModule({ providers: [{ provide: PageService, useValue: page }] });
  const allowed = TestBed.runInInjectionContext(() => ownDocument(null as never, { url } as never));
  return { allowed, load: page.load };
}

describe('ownDocument', () => {
  it('guards the registration', () => {
    expect(routes[0]?.canActivate).toEqual([ownDocument]);
  });

  it.each([
    ['the server render, which cannot know the document', null, '/registro'],
    ['a document served for the registration', '/registro', '/registro?from=home'],
    ['a document served under it', '/registro/', '/registro'],
    ['an address the policy would not cover either', '/', '/registro;a=1'],
  ])('lets through %s', (_case, loaded, url) => {
    const { allowed, load } = enter(loaded, url);

    expect(allowed).toBe(true);
    expect(load).not.toHaveBeenCalled();
  });

  it.each([
    ['/', '/registro'],
    ['/registrosx', '/registro?from=home#form'],
  ])('loads the document when the one of %s reaches %s', (loaded, url) => {
    const { allowed, load } = enter(loaded, url);

    expect(allowed).toBe(false);
    expect(load).toHaveBeenCalledExactlyOnceWith(url);
  });
});
