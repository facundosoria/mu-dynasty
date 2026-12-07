import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ApiError, ConnectivityService, LoggerService, StorageService } from '@core';
import { SearchIndexService } from './search-index.service';
import { SEARCH_DELAY_MS, SearchStore } from './search.store';
import { fakeIndex } from './search.testing';

const problem = {
  kind: 'network',
  status: 0,
  code: 'network',
  title: 'Sin conexión',
  detail: null,
  traceId: null,
  fieldErrors: [],
  retryAfterSeconds: null,
  extensions: {},
} as const;

async function setup(load = vi.fn(() => Promise.resolve()), stored: unknown = []) {
  const index = fakeIndex(load);
  const search = vi.fn(index.search);
  const storage = { get: vi.fn(() => stored), set: vi.fn() };
  const online = signal(true);
  TestBed.configureTestingModule({
    providers: [
      SearchStore,
      { provide: SearchIndexService, useValue: { load, search } },
      { provide: StorageService, useValue: storage },
      { provide: ConnectivityService, useValue: { online } },
      { provide: LoggerService, useValue: { error: vi.fn() } },
    ],
  });
  const store = TestBed.inject(SearchStore);
  const pause = async (): Promise<void> => {
    TestBed.tick();
    await vi.advanceTimersByTimeAsync(SEARCH_DELAY_MS);
  };
  await pause();
  const type = async (query: string): Promise<void> => {
    store.setQuery(query);
    await pause();
  };
  const titles = (): string[] => store.options().map((option) => option.hit.title);
  return { store, load, search, storage, online, pause, type, titles };
}

describe('SearchStore', () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });
  afterEach(() => {
    vi.useRealTimers();
  });

  it('loads the index as soon as it exists, and offers the quick accesses', async () => {
    const { store, load, titles } = await setup();

    expect(load).toHaveBeenCalledOnce();
    expect(store.status()).toBe('ready');
    expect(titles()).toEqual(['Descargas', 'Crear cuenta', 'Wiki', 'Ranking']);
    expect(store.resultCount()).toBeNull();
  });

  it('searches only after a pause in the typing', async () => {
    const { store, search } = await setup();
    search.mockClear();

    store.setQuery('drag');
    await vi.advanceTimersByTimeAsync(SEARCH_DELAY_MS - 1);
    store.setQuery('dragon');
    expect(search).not.toHaveBeenCalled();
    await vi.advanceTimersByTimeAsync(SEARCH_DELAY_MS);

    expect(search).toHaveBeenCalledExactlyOnceWith('dragon');
  });

  it('groups what it finds, within the limit of each group, and counts it', async () => {
    const { store, type } = await setup();

    await type('dragon');

    expect(store.groups().map((group) => group.key)).toEqual(['items', 'sets', 'news']);
    expect(store.groups()[0]?.options).toHaveLength(5);
    expect(store.resultCount()).toBe(7);
  });

  it('says there is nothing and still offers somewhere to go', async () => {
    const { store, type } = await setup();

    await type('zzzzz');

    expect(store.resultCount()).toBe(0);
    expect(store.groups().map((group) => group.key)).toEqual(['quick']);
  });

  it('moves the active option around the ends, and to either end', async () => {
    const { store } = await setup();

    store.move(-1);
    expect(store.activeIndex()).toBe(3);
    store.move(1);
    expect(store.activeIndex()).toBe(0);
    store.last();
    expect(store.activeIndex()).toBe(3);
    store.first();
    expect(store.activeIndex()).toBe(0);
    store.activate(99);
    expect(store.activeIndex()).toBe(3);
  });

  it('goes back to the first option with every new list', async () => {
    const { store, type } = await setup();
    store.last();

    await type('dragon');

    expect(store.activeIndex()).toBe(0);
  });

  it('chooses the active result and remembers it', async () => {
    const { store, storage, type } = await setup();
    await type('warrior');

    expect(store.select()?.title).toBe('Warrior');
    expect(storage.set).toHaveBeenCalledWith('search:recent', [
      expect.objectContaining({ title: 'Warrior' }),
    ]);
    expect(store.recent()).toHaveLength(1);
  });

  it('does not remember a quick access', async () => {
    const { store, storage } = await setup();

    expect(store.select()?.url).toBe('/descargas');
    expect(storage.set).not.toHaveBeenCalled();
  });

  it('searches at once when a choice comes before the pause ends', async () => {
    const { store } = await setup();

    store.setQuery('warrior');

    expect(store.select()?.title).toBe('Warrior');
  });

  it('restores what was chosen before', async () => {
    const stored = [{ id: 'a', type: 'item', title: 'Sword', subtitle: 's', url: '/wiki' }];
    const { titles } = await setup(undefined, stored);

    expect(titles()).toContain('Sword');
  });

  it('waits for the index and answers what was typed meanwhile', async () => {
    let arrive: () => void = () => undefined;
    const load = vi.fn(() => new Promise<void>((resolve) => (arrive = resolve)));
    const { store, type } = await setup(load);

    await type('warrior');
    expect(store.indexState().status).toBe('loading');
    expect(store.options()).toEqual([]);
    expect(store.select()).toBeNull();
    store.move(1);
    store.last();
    expect(store.activeIndex()).toBe(0);

    arrive();
    await vi.advanceTimersByTimeAsync(0);

    expect(store.options()[0]?.hit.title).toBe('Warrior');
  });

  it('tells a lost connection and tries again when it comes back', async () => {
    const load = vi.fn(() => Promise.resolve()).mockRejectedValueOnce(new ApiError(problem));
    const { store, online, pause } = await setup(load);
    expect(store.status()).toBe('error');
    expect(store.indexState().status).toBe('offline');

    online.set(false);
    await pause();
    online.set(true);
    await pause();

    expect(store.status()).toBe('ready');
    expect(load).toHaveBeenCalledTimes(2);
  });

  it('words an answer that is not the index, and can be retried', async () => {
    const load = vi.fn(() => Promise.resolve()).mockRejectedValueOnce(new SyntaxError('bad'));
    const { store } = await setup(load);
    expect(store.indexState()).toMatchObject({
      status: 'error',
      problem: { title: 'Algo salió mal' },
    });

    await store.load();

    expect(store.status()).toBe('ready');
  });
});
