import { TestBed } from '@angular/core/testing';
import { RouterLink, provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { Link } from './link';
import { LINK_PRELOADER } from './link-preloader';
import { PRELOAD_ON_CONTACT_ONLY, PreloadOnIntent } from './preload-on-intent';

const TEMPLATE = '<a mu-link routerLink="/ranking" (intent)="heard($event)">Ranking</a>';

/** What the stand-in of IntersectionObserver was asked to do. */
let notify: (visible: boolean) => void;
const disconnect = vi.fn();

class FakeObserver {
  constructor(callback: (entries: { isIntersecting: boolean }[]) => void) {
    notify = (isIntersecting) => {
      callback([{ isIntersecting }]);
    };
  }

  observe = vi.fn();
  disconnect = disconnect;
}

async function show({ touch = false, frame = false } = {}) {
  const preload = vi.fn();
  const heard = vi.fn();
  vi.stubGlobal('matchMedia', () => ({ matches: touch }));
  const { fixture } = await render(TEMPLATE, {
    imports: [Link, PreloadOnIntent, RouterLink],
    componentProperties: { heard },
    providers: [
      provideRouter([]),
      { provide: LINK_PRELOADER, useValue: { preload } },
      ...(frame ? [PRELOAD_ON_CONTACT_ONLY] : []),
    ],
  });
  await fixture.whenStable();
  return { preload, heard, fixture, link: screen.getByRole('link', { name: 'Ranking' }) };
}

describe('PreloadOnIntent', () => {
  beforeEach(() => {
    disconnect.mockClear();
    vi.stubGlobal('IntersectionObserver', FakeObserver);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it.each([
    ['the pointer reaches it', (link: Element) => fireEvent.pointerEnter(link)],
    ['it takes the focus', (link: Element) => fireEvent.focus(link)],
  ])('tells where the link leads when %s', async (_case, interact) => {
    const { link, preload, heard } = await show();
    expect(preload).not.toHaveBeenCalled();

    interact(link);

    expect(heard).toHaveBeenCalledWith('/ranking');
    expect(preload).toHaveBeenCalledWith('/ranking');
  });

  it('tells it once the link comes into view where nothing can hover', async () => {
    const { preload, fixture } = await show({ touch: true });

    notify(false);
    expect(preload).not.toHaveBeenCalled();
    notify(true);

    expect(preload).toHaveBeenCalledWith('/ranking');
    fixture.destroy();
    expect(disconnect).toHaveBeenCalled();
  });

  it('waits, in the frame of the site, for the link to be reached even where nothing hovers', async () => {
    notify = () => undefined;
    const watched = vi.fn();
    vi.stubGlobal(
      'IntersectionObserver',
      class extends FakeObserver {
        override observe = watched;
      },
    );
    const { link, preload } = await show({ touch: true, frame: true });
    expect(watched).not.toHaveBeenCalled();
    expect(preload).not.toHaveBeenCalled();

    // What a finger does as it lands on the link.
    fireEvent.pointerEnter(link);

    expect(preload).toHaveBeenCalledWith('/ranking');
  });

  it('stays quiet about a link that leads nowhere yet', async () => {
    const { link, preload } = await show();
    link.removeAttribute('href');

    fireEvent.pointerEnter(link);

    expect(preload).not.toHaveBeenCalled();
  });

  it('works where the browser cannot be asked about hovering', async () => {
    vi.stubGlobal('matchMedia', undefined);
    const preload = vi.fn();
    const { fixture } = await render(TEMPLATE, {
      imports: [Link, PreloadOnIntent, RouterLink],
      componentProperties: { heard: vi.fn() },
      providers: [provideRouter([]), { provide: LINK_PRELOADER, useValue: { preload } }],
    });

    await fixture.whenStable();

    expect(preload).not.toHaveBeenCalled();
  });

  it('does nothing until the application connects a preloader', () => {
    TestBed.configureTestingModule({});

    expect(() => {
      TestBed.inject(LINK_PRELOADER).preload('/ranking');
    }).not.toThrow();
  });
});
