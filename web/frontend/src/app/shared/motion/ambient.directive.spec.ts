import { DOCUMENT, PLATFORM_ID, type Provider } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { render, screen } from '@testing-library/angular';
import { Ambient } from './ambient.directive';

class FakeObserver {
  static latest: FakeObserver | undefined;
  readonly observed: Element[] = [];
  disconnected = false;

  constructor(
    private readonly callback: (entries: { isIntersecting: boolean }[]) => void,
    readonly options: IntersectionObserverInit,
  ) {
    FakeObserver.latest = this;
  }

  observe(element: Element): void {
    this.observed.push(element);
  }

  disconnect(): void {
    this.disconnected = true;
  }

  report(...visible: boolean[]): void {
    this.callback(visible.map((isIntersecting) => ({ isIntersecting })));
  }
}

/** jsdom has no IntersectionObserver: the window of the page gets this one. */
function installObserver(): void {
  Object.defineProperty(globalThis.document.defaultView, 'IntersectionObserver', {
    configurable: true,
    value: FakeObserver,
  });
}

function removeObserver(): void {
  Reflect.deleteProperty(globalThis.document.defaultView ?? {}, 'IntersectionObserver');
}

async function ambient(providers: Provider[] = []) {
  const view = await render('<div data-testid="host" muAmbient></div>', {
    imports: [Ambient],
    providers,
  });
  const host = screen.getByTestId('host');
  return { fixture: view.fixture, host, state: () => host.getAttribute('data-ambient') };
}

function setVisibility(state: DocumentVisibilityState): void {
  const page = TestBed.inject(DOCUMENT);
  Object.defineProperty(page, 'visibilityState', { configurable: true, get: () => state });
  page.dispatchEvent(new Event('visibilitychange'));
}

describe('Ambient', () => {
  beforeEach(() => {
    FakeObserver.latest = undefined;
    installObserver();
  });

  afterEach(() => {
    setVisibility('visible');
    removeObserver();
  });

  it('watches its host and leaves it running while it is on screen', async () => {
    const view = await ambient();

    FakeObserver.latest?.report(true);

    expect(FakeObserver.latest?.observed).toEqual([view.host]);
    expect(FakeObserver.latest?.options.threshold).toBe(0);
    expect(view.state()).toBeNull();
  });

  it('pauses off screen and resumes when it comes back', async () => {
    const view = await ambient();

    FakeObserver.latest?.report(false);
    expect(view.state()).toBe('paused');

    FakeObserver.latest?.report(false, true);
    expect(view.state()).toBeNull();
  });

  it('keeps its state when a notification brings nothing', async () => {
    const view = await ambient();
    FakeObserver.latest?.report(false);

    FakeObserver.latest?.report();

    expect(view.state()).toBe('paused');
  });

  it('pauses in a hidden tab, and stays paused there off screen', async () => {
    const view = await ambient();

    setVisibility('hidden');
    expect(view.state()).toBe('paused');

    FakeObserver.latest?.report(false);
    setVisibility('visible');
    expect(view.state()).toBe('paused');

    FakeObserver.latest?.report(true);
    expect(view.state()).toBeNull();
  });

  it('only follows the tab where there is no intersection observer', async () => {
    removeObserver();
    const view = await ambient();
    expect(view.state()).toBeNull();

    setVisibility('hidden');

    expect(view.state()).toBe('paused');
  });

  it('disconnects when it is destroyed', async () => {
    const view = await ambient();

    view.fixture.destroy();
    setVisibility('hidden');

    expect(FakeObserver.latest?.disconnected).toBe(true);
    expect(view.state()).toBeNull();
  });

  it('does nothing on the server', async () => {
    const view = await ambient([{ provide: PLATFORM_ID, useValue: 'server' }]);

    setVisibility('hidden');

    expect(FakeObserver.latest).toBeUndefined();
    expect(view.state()).toBeNull();
  });
});
