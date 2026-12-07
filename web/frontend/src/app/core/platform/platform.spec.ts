import { DOCUMENT, PLATFORM_ID, type Provider } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { BreakpointObserver } from '@angular/cdk/layout';
import { BehaviorSubject } from 'rxjs';
import { ClipboardService } from './clipboard.service';
import { Clock } from './clock';
import { ConnectivityService } from './connectivity.service';
import { CookieService } from './cookie.service';
import { FileDownloadService } from './file-download.service';
import { HeadService } from './head.service';
import { IdService } from './id.service';
import { LoggerService } from './logger.service';
import { PageService } from './page.service';
import { ShareService } from './share.service';
import { StorageService } from './storage.service';
import { StylesheetService } from './stylesheet.service';
import { ViewportService } from './viewport.service';
import { VisibilityService } from './visibility.service';

const ON_SERVER: Provider = { provide: PLATFORM_ID, useValue: 'server' };
const UUID_V4 = /^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/;

/** A document whose window is the given object, for what jsdom does not implement. */
function documentWith(view: object): Provider {
  const real = globalThis.document;
  const fake = new Proxy(real, {
    get(target, property) {
      if (property === 'defaultView') return view;
      const value: unknown = Reflect.get(target, property);
      return typeof value === 'function' ? (value.bind(target) as unknown) : value;
    },
  });
  return { provide: DOCUMENT, useValue: fake };
}

function localStorageOfThePage(): Storage | undefined {
  const storage = globalThis.document.defaultView?.localStorage;
  return storage;
}

function setVisibility(state: DocumentVisibilityState): void {
  const page = TestBed.inject(DOCUMENT);
  Object.defineProperty(page, 'visibilityState', { configurable: true, get: () => state });
  page.dispatchEvent(new Event('visibilitychange'));
}

describe('Clock', () => {
  beforeEach(() => {
    vi.useFakeTimers({ now: 1_000_000 });
  });

  afterEach(() => {
    setVisibility('visible');
    vi.useRealTimers();
  });

  it('ticks every second', () => {
    const clock = TestBed.inject(Clock);
    TestBed.tick();

    vi.advanceTimersByTime(2000);

    expect(clock.now()).toBe(1_002_000);
  });

  it('catches up between two ticks when it is asked to', () => {
    const clock = TestBed.inject(Clock);
    TestBed.tick();

    vi.advanceTimersByTime(400);

    expect(clock.refresh()).toBe(1_000_400);
    expect(clock.now()).toBe(1_000_400);
  });

  it('stops while the tab is hidden and catches up when it is seen again', () => {
    const clock = TestBed.inject(Clock);
    TestBed.tick();

    setVisibility('hidden');
    TestBed.tick();
    vi.advanceTimersByTime(5000);
    expect(clock.now()).toBe(1_000_000);

    setVisibility('visible');
    TestBed.tick();
    expect(clock.now()).toBe(1_005_000);
    expect(TestBed.inject(VisibilityService).visible()).toBe(true);
  });

  it('stays at the time of the render on the server', () => {
    TestBed.configureTestingModule({ providers: [ON_SERVER] });
    const clock = TestBed.inject(Clock);
    TestBed.tick();

    vi.advanceTimersByTime(5000);

    expect(clock.now()).toBe(1_000_000);
    expect(TestBed.inject(VisibilityService).visible()).toBe(true);
  });
});

describe('ConnectivityService', () => {
  it('follows the connection events', () => {
    const view = Object.assign(new EventTarget(), { navigator: { onLine: false } });
    TestBed.configureTestingModule({ providers: [documentWith(view)] });
    const connectivity = TestBed.inject(ConnectivityService);

    expect(connectivity.online()).toBe(false);
    view.dispatchEvent(new Event('online'));
    expect(connectivity.online()).toBe(true);
    view.dispatchEvent(new Event('offline'));
    expect(connectivity.online()).toBe(false);
  });

  it('is online on the server', () => {
    TestBed.configureTestingModule({ providers: [ON_SERVER] });

    expect(TestBed.inject(ConnectivityService).online()).toBe(true);
  });
});

describe('StorageService', () => {
  beforeEach(() => {
    localStorageOfThePage()?.clear();
  });

  it('keeps values under its own prefix', () => {
    const storage = TestBed.inject(StorageService);

    storage.set('choice', { id: 7 });

    expect(storage.get('choice', null)).toEqual({ id: 7 });
    expect(TestBed.inject(DOCUMENT).defaultView?.localStorage.getItem('mu:choice')).toBe(
      '{"id":7}',
    );
    storage.remove('choice');
    expect(storage.get('choice', 'none')).toBe('none');
  });

  it('gives the fallback for a value that is not JSON', () => {
    TestBed.inject(DOCUMENT).defaultView?.localStorage.setItem('mu:broken', '{');

    expect(TestBed.inject(StorageService).get('broken', 3)).toBe(3);
  });

  it('never fails when the browser blocks storage', () => {
    const view = {
      get localStorage(): Storage {
        throw new DOMException('blocked', 'SecurityError');
      },
    };
    TestBed.configureTestingModule({ providers: [documentWith(view)] });
    const storage = TestBed.inject(StorageService);

    storage.set('a', 1);
    storage.remove('a');

    expect(storage.get('a', 2)).toBe(2);
  });

  it('does nothing on the server', () => {
    TestBed.configureTestingModule({ providers: [ON_SERVER] });
    const storage = TestBed.inject(StorageService);

    storage.set('a', 1);

    expect(storage.get('a', 2)).toBe(2);
  });
});

describe('ClipboardService', () => {
  const copyWith = (navigator: object): Promise<boolean> => {
    TestBed.configureTestingModule({ providers: [documentWith({ navigator })] });
    return TestBed.inject(ClipboardService).copy('text');
  };

  it('writes the text', async () => {
    const writeText = vi.fn(() => Promise.resolve());

    expect(await copyWith({ clipboard: { writeText } })).toBe(true);
    expect(writeText).toHaveBeenCalledWith('text');
  });

  it('answers false when writing is refused', async () => {
    const writeText = (): Promise<void> => Promise.reject(new Error('no'));

    expect(await copyWith({ clipboard: { writeText } })).toBe(false);
  });

  it('answers false without a clipboard', async () => {
    expect(await copyWith({})).toBe(false);
  });
});

describe('ShareService', () => {
  const CONTENT = { title: 'a', text: 'b', url: 'https://x.example/' };
  const service = (navigator: object): ShareService => {
    TestBed.configureTestingModule({ providers: [documentWith({ navigator })] });
    return TestBed.inject(ShareService);
  };

  it('opens the share sheet of the device', async () => {
    const share = vi.fn(() => Promise.resolve());
    const sharing = service({ share });

    expect(sharing.canShare()).toBe(true);
    expect(await sharing.share(CONTENT)).toBe(true);
    expect(share).toHaveBeenCalledWith(CONTENT);
  });

  it('answers false when the user closes the sheet', async () => {
    const sharing = service({ share: () => Promise.reject(new Error('AbortError')) });

    expect(await sharing.share(CONTENT)).toBe(false);
  });

  it('cannot share on a device without the sheet', async () => {
    const sharing = service({});

    expect(sharing.canShare()).toBe(false);
    expect(await sharing.share(CONTENT)).toBe(false);
  });

  it('cannot share on the server', () => {
    TestBed.configureTestingModule({ providers: [ON_SERVER] });

    expect(TestBed.inject(ShareService).canShare()).toBe(false);
  });
});

describe('LoggerService', () => {
  it.each(['info', 'warn', 'error'] as const)('writes %s messages to the console', (level) => {
    const written = vi.spyOn(console, level).mockImplementation(() => undefined);

    TestBed.inject(LoggerService)[level]('message');

    expect(written).toHaveBeenCalledWith('message');
    written.mockRestore();
  });

  it('never writes bodies or secrets', () => {
    const written = vi.spyOn(console, 'error').mockImplementation(() => undefined);

    TestBed.inject(LoggerService).error('failed', {
      url: '/api/accounts',
      requestBody: { a: 1 },
      password: 'secret',
    });

    expect(written).toHaveBeenCalledWith('failed', {
      url: '/api/accounts',
      requestBody: '[redacted]',
      password: '[redacted]',
    });
    written.mockRestore();
  });
});

describe('ViewportService', () => {
  it('follows the breakpoint of the tokens', () => {
    const state = new BehaviorSubject({ matches: false });
    const observer = { observe: vi.fn(() => state), isMatched: () => false };
    TestBed.configureTestingModule({
      providers: [{ provide: BreakpointObserver, useValue: observer }],
    });
    const viewport = TestBed.inject(ViewportService);

    const wide = viewport.atLeast('lg');
    state.next({ matches: true });

    expect(wide()).toBe(true);
    expect(viewport.atLeast('lg')).toBe(wide);
    expect(observer.observe).toHaveBeenCalledExactlyOnceWith('(min-width: 1024px)');
  });

  it('answers false on the server, which renders the narrow layout', () => {
    TestBed.configureTestingModule({ providers: [ON_SERVER] });

    expect(TestBed.inject(ViewportService).atLeast('sm')()).toBe(false);
  });
});

describe('FileDownloadService', () => {
  it('offers the content as a file and releases it', () => {
    const URLs = { createObjectURL: vi.fn(() => 'blob:1'), revokeObjectURL: vi.fn() };
    TestBed.configureTestingModule({ providers: [documentWith({ URL: URLs })] });
    const clicked: string[] = [];
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
      this: HTMLAnchorElement,
    ) {
      clicked.push(this.download);
    });

    TestBed.inject(FileDownloadService).download('event.ics', 'text/calendar', 'BEGIN');

    expect(clicked).toEqual(['event.ics']);
    expect(URLs.revokeObjectURL).toHaveBeenCalledWith('blob:1');
    click.mockRestore();
  });

  it('does nothing on the server', () => {
    const URLs = { createObjectURL: vi.fn() };
    TestBed.configureTestingModule({ providers: [ON_SERVER, documentWith({ URL: URLs })] });

    TestBed.inject(FileDownloadService).download('a', 'text/plain', 'b');

    expect(URLs.createObjectURL).not.toHaveBeenCalled();
  });
});

describe('IdService', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('makes a different version 4 UUID each time', () => {
    const ids = TestBed.inject(IdService);
    const first = ids.uuid();

    expect(first).toMatch(UUID_V4);
    expect(ids.uuid()).not.toBe(first);
  });

  it('still makes one without a secure context', () => {
    const real = globalThis.crypto;
    vi.stubGlobal('crypto', { getRandomValues: real.getRandomValues.bind(real) });

    expect(TestBed.inject(IdService).uuid()).toMatch(UUID_V4);
  });
});

describe('HeadService', () => {
  it('keeps a single link and a single block of structured data', () => {
    const head = TestBed.inject(HeadService);
    const page = TestBed.inject(DOCUMENT);

    head.setLink('canonical', 'https://a.example/');
    head.setLink('canonical', 'https://b.example/');
    head.setJsonLd({ name: '</script>' });

    const links = page.head.querySelectorAll('link[rel="canonical"]');
    expect(links).toHaveLength(1);
    expect(links[0]?.getAttribute('href')).toBe('https://b.example/');
    const data = page.head.querySelector('script[type="application/ld+json"]');
    expect(data?.textContent).toBe('{"name":"\\u003c/script>"}');

    head.setLink('canonical', null);
    head.setJsonLd(null);
    expect(page.head.querySelector('[data-mu-head]')).toBeNull();
  });
});

describe('CookieService and PageService', () => {
  it('reads back the cookie it writes', () => {
    const cookies = TestBed.inject(CookieService);

    cookies.write('mu_test', 'a b');

    expect(cookies.read('mu_test')).toBe('a b');
    expect(cookies.read('mu_other')).toBeNull();
  });

  it('reloads the page', () => {
    const reload = vi.fn();
    TestBed.configureTestingModule({ providers: [documentWith({ location: { reload } })] });

    TestBed.inject(PageService).reload();

    expect(reload).toHaveBeenCalled();
  });

  it('does nothing on the server', () => {
    const reload = vi.fn();
    TestBed.configureTestingModule({
      providers: [ON_SERVER, documentWith({ location: { reload } })],
    });
    const cookies = TestBed.inject(CookieService);

    cookies.write('mu_server', '1');
    TestBed.inject(PageService).reload();

    expect(cookies.read('mu_server')).toBeNull();
    expect(reload).not.toHaveBeenCalled();
  });
});

describe('PageService', () => {
  const HOME = 'https://mu.example/';

  function view(entries: readonly { name: string }[] = [{ name: `${HOME}ranking?page=2` }]) {
    return {
      performance: { getEntriesByType: vi.fn(() => entries) },
      location: { href: HOME, assign: vi.fn(), replace: vi.fn(), reload: vi.fn() },
    };
  }

  function service(fake: object, providers: Provider[] = []): PageService {
    TestBed.configureTestingModule({ providers: [...providers, documentWith(fake)] });
    return TestBed.inject(PageService);
  }

  it('tells the path the document was served for', () => {
    const fake = view();

    expect(service(fake).loadedPath()).toBe('/ranking');
    expect(fake.performance.getEntriesByType).toHaveBeenCalledWith('navigation');
  });

  it.each([[[]], [[{ name: 'document' }]]])('does not know it from %o', (entries) => {
    expect(service(view(entries)).loadedPath()).toBeNull();
  });

  it('loads the document of an address, keeping its query', () => {
    const fake = view();

    service(fake).load('/registro?from=home#form');

    expect(fake.location.assign).toHaveBeenCalledWith(`${HOME}registro?from=home#form`);
    expect(fake.location.replace).not.toHaveBeenCalled();
  });

  it('takes the place in the history of an address already shown', () => {
    const fake = view();
    fake.location.href = `${HOME}registro`;

    service(fake).load('/registro');

    expect(fake.location.replace).toHaveBeenCalledWith(`${HOME}registro`);
    expect(fake.location.assign).not.toHaveBeenCalled();
  });

  it('does neither on the server', () => {
    const fake = view();
    const page = service(fake, [ON_SERVER]);

    page.load('/registro');

    expect(page.loadedPath()).toBeNull();
    expect(fake.location.assign).not.toHaveBeenCalled();
  });
});

describe('StylesheetService', () => {
  it('lists the custom properties with a prefix, also inside layers and other rules', () => {
    const rule = (properties: Record<string, string>, cssRules?: unknown[]): object => ({
      style: Object.assign(Object.keys(properties), {
        getPropertyValue: (name: string) => ` ${properties[name] ?? ''}`,
      }),
      cssRules,
    });
    const sheet = {
      cssRules: [{ cssRules: [rule({ '--mu-space-1': '4px', '--other': '1' })] }],
    };
    TestBed.configureTestingModule({
      providers: [{ provide: DOCUMENT, useValue: { styleSheets: [sheet] } }],
    });

    expect(TestBed.inject(StylesheetService).customProperties('--mu-')).toEqual([
      { name: '--mu-space-1', value: '4px' },
    ]);
  });
});
