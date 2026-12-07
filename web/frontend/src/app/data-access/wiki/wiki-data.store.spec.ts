import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ConnectivityService, LoggerService } from '@core';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { WIKI_DATA_LOADER, WikiDataResponseError, type WikiDataLoader } from './wiki-data.loader';
import { WikiDataStore } from './wiki-data.store';

/** The copy that `wiki:sync` puts among the static files before the tests. */
const json = (): unknown => JSON.parse(readFileSync(resolve('public/wiki/wiki-data.json'), 'utf8'));

function setup(load: WikiDataLoader['load']) {
  const online = signal(true);
  const logger = { error: vi.fn(), warn: vi.fn(), info: vi.fn() };
  const loader = { load: vi.fn(load) };
  TestBed.configureTestingModule({
    providers: [
      { provide: WIKI_DATA_LOADER, useValue: loader },
      { provide: ConnectivityService, useValue: { online } },
      { provide: LoggerService, useValue: logger },
    ],
  });
  return { store: TestBed.inject(WikiDataStore), loader, logger, online };
}

describe('WikiDataStore', () => {
  it('has nothing until a screen asks', () => {
    const { store, loader } = setup(() => Promise.resolve(json()));

    expect(store.viewState()).toEqual({ status: 'loading' });
    expect(store.data()).toBeNull();
    expect(store.ready()).toBe(false);
    expect(store.itemsById().size).toBe(0);
    expect(loader.load).not.toHaveBeenCalled();
  });

  it('loads the data once, however many times it is asked', async () => {
    const { store, loader } = setup(() => Promise.resolve(json()));

    const first = store.ensureLoaded();
    expect(store.ensureLoaded()).toBe(first);
    await first;
    await store.ensureLoaded();

    expect(loader.load).toHaveBeenCalledTimes(1);
    expect(store.ready()).toBe(true);
    expect(store.viewState()).toMatchObject({ status: 'ready', refreshing: false });
    expect(store.itemsById().size).toBe(602);
    expect(store.itemsById().get('8-1')?.name).toBe('Dragon Armor');
  });

  it('keeps the application unstable until the data arrives', async () => {
    let answer: (value: unknown) => void = () => undefined;
    const { store } = setup(() => new Promise((done) => (answer = done)));
    let stable = false;

    const loading = store.ensureLoaded();
    const settled = TestBed.inject(ApplicationRef)
      .whenStable()
      .then(() => (stable = true));
    await new Promise((done) => setTimeout(done));
    expect(stable).toBe(false);

    answer(json());
    await loading;
    await settled;
    expect(stable).toBe(true);
  });

  it.each([
    ['no response', new TypeError('Failed to fetch'), { status: 'offline' }],
    [
      'a failed response',
      new WikiDataResponseError(503),
      { status: 'error', problem: { kind: 'unavailable', status: 503 } },
    ],
    [
      'a broken file',
      new SyntaxError('Unexpected token'),
      { status: 'error', problem: { kind: 'unexpected', title: 'Algo salió mal' } },
    ],
  ])('shows %s without rejecting', async (_case, failure, expected) => {
    const { store, logger } = setup(() => Promise.reject(failure));

    await expect(store.ensureLoaded()).resolves.toBeUndefined();

    expect(store.viewState()).toMatchObject(expected);
    expect(store.ready()).toBe(false);
    expect(logger.error).toHaveBeenCalledOnce();
  });

  it('rejects data with a wrong shape', async () => {
    const { store } = setup(() => Promise.resolve({ items: [] }));

    await store.ensureLoaded();

    expect(store.viewState()).toMatchObject({ status: 'error' });
    expect(store.data()).toBeNull();
  });

  it('is offline when a load fails without connection', async () => {
    const { store, online } = setup(() => Promise.reject(new WikiDataResponseError(503)));
    online.set(false);

    await store.ensureLoaded();

    expect(store.viewState()).toEqual({ status: 'offline' });
  });

  it('tries again on the next call after a failure', async () => {
    const { store, loader } = setup(() => Promise.resolve(json()));
    loader.load.mockRejectedValueOnce(new TypeError('Failed to fetch'));

    await store.ensureLoaded();
    await store.ensureLoaded();

    expect(loader.load).toHaveBeenCalledTimes(2);
    expect(store.ready()).toBe(true);
  });

  it('tries again by itself when the connection comes back', async () => {
    const { store, loader, online } = setup(() => Promise.resolve(json()));
    loader.load.mockRejectedValueOnce(new TypeError('Failed to fetch'));
    TestBed.tick();
    await store.ensureLoaded();

    online.set(false);
    TestBed.tick();
    online.set(true);
    TestBed.tick();
    await store.ensureLoaded();

    expect(loader.load).toHaveBeenCalledTimes(2);
    expect(store.ready()).toBe(true);
  });

  it('does not load by itself on reconnection if nobody asked or it is loaded', async () => {
    const { store, loader, online } = setup(() => Promise.resolve(json()));
    const reconnect = (): void => {
      online.set(false);
      TestBed.tick();
      online.set(true);
      TestBed.tick();
    };

    reconnect();
    expect(loader.load).not.toHaveBeenCalled();
    await store.ensureLoaded();
    reconnect();

    expect(loader.load).toHaveBeenCalledTimes(1);
  });
});
