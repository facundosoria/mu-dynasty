import { MediaMatcher } from '@angular/cdk/layout';
import { ApplicationRef, DOCUMENT, PLATFORM_ID, type Provider } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MotionService } from './motion.service';

const REDUCED = '(prefers-reduced-motion: reduce)';
const FINE = '(hover: hover) and (pointer: fine)';

type Listener = (list: { matches: boolean; media: string }) => void;

/** The media queries of a system whose answers can change while the test runs. */
function fakeSystem(initial: readonly string[] = []) {
  const matching = new Set(initial);
  const listeners = new Map<string, Set<Listener>>();
  const matcher = {
    matchMedia: (query: string) => {
      const own = listeners.get(query) ?? new Set<Listener>();
      listeners.set(query, own);
      return {
        media: query,
        get matches() {
          return matching.has(query);
        },
        addListener: (listener: Listener) => own.add(listener),
        removeListener: (listener: Listener) => own.delete(listener),
      };
    },
  };
  return {
    provider: { provide: MediaMatcher, useValue: matcher } satisfies Provider,
    set(query: string, matches: boolean): void {
      if (matches) matching.add(query);
      else matching.delete(query);
      for (const listener of listeners.get(query) ?? []) listener({ matches, media: query });
    },
  };
}

function serviceWith(...providers: Provider[]): MotionService {
  TestBed.configureTestingModule({ providers });
  return TestBed.inject(MotionService);
}

describe('MotionService', () => {
  const root = () => TestBed.inject(DOCUMENT).documentElement;

  afterEach(() => {
    root().removeAttribute('data-motion');
    Reflect.deleteProperty(TestBed.inject(DOCUMENT), 'startViewTransition');
  });

  it.each([
    { system: false, user: null, reduced: false, attribute: null },
    { system: true, user: null, reduced: true, attribute: null },
    { system: false, user: 'reduced', reduced: true, attribute: 'reduced' },
    { system: true, user: 'reduced', reduced: true, attribute: 'reduced' },
    { system: false, user: 'full', reduced: false, attribute: 'full' },
    { system: true, user: 'full', reduced: false, attribute: 'full' },
  ] as const)(
    'resolves system reduced=$system and user=$user',
    ({ system, user, reduced, attribute }) => {
      const motion = serviceWith(fakeSystem(system ? [REDUCED] : []).provider);

      motion.setUserPreference(user);

      expect(motion.reduced()).toBe(reduced);
      expect(root().getAttribute('data-motion')).toBe(attribute);
    },
  );

  it('removes the attribute when the user goes back to following the system', () => {
    const motion = serviceWith(fakeSystem().provider);
    motion.setUserPreference('reduced');

    motion.setUserPreference(null);

    expect(root().hasAttribute('data-motion')).toBe(false);
    expect(motion.reduced()).toBe(false);
  });

  it('reacts when the system changes its mind', async () => {
    const system = fakeSystem();
    const motion = serviceWith(system.provider);
    expect([motion.reduced(), motion.finePointer()]).toEqual([false, false]);

    system.set(REDUCED, true);
    system.set(FINE, true);

    await vi.waitFor(() => {
      expect([motion.reduced(), motion.finePointer()]).toEqual([true, true]);
    });
  });

  it('knows nothing and touches nothing on the server', () => {
    const motion = serviceWith(fakeSystem([REDUCED, FINE]).provider, {
      provide: PLATFORM_ID,
      useValue: 'server',
    });
    const update = vi.fn();

    motion.setUserPreference('reduced');
    motion.transition(update);

    expect([motion.reduced(), motion.finePointer()]).toEqual([false, false]);
    expect(root().hasAttribute('data-motion')).toBe(false);
    expect(update).toHaveBeenCalledOnce();
  });

  describe('transition', () => {
    /** Stands for the browser API: it runs the callback when the test says so. */
    function supportTransitions(page: Document) {
      let callback: (() => void) | undefined;
      const start = vi.fn((run: () => void) => {
        callback = run;
        return { ready: Promise.reject(new Error('skipped')), finished: Promise.resolve() };
      });
      Object.defineProperty(page, 'startViewTransition', { configurable: true, value: start });
      return { start, run: () => callback?.() };
    }

    it('applies the change at once where the browser has no view transitions', () => {
      const motion = serviceWith(fakeSystem().provider);
      const update = vi.fn();

      motion.transition(update);

      expect(update).toHaveBeenCalledOnce();
    });

    it('applies the change inside a view transition and renders before it ends', () => {
      const motion = serviceWith(fakeSystem().provider);
      const browser = supportTransitions(TestBed.inject(DOCUMENT));
      const calls: string[] = [];
      vi.spyOn(TestBed.inject(ApplicationRef), 'tick').mockImplementation(() => {
        calls.push('render');
      });

      motion.transition(() => calls.push('update'));
      expect(calls).toEqual([]);
      browser.run();

      expect(calls).toEqual(['update', 'render']);
    });

    it('skips the view transition with reduced motion', () => {
      const motion = serviceWith(fakeSystem([REDUCED]).provider);
      const browser = supportTransitions(TestBed.inject(DOCUMENT));
      const update = vi.fn();

      motion.transition(update);

      expect(browser.start).not.toHaveBeenCalled();
      expect(update).toHaveBeenCalledOnce();
    });
  });
});
