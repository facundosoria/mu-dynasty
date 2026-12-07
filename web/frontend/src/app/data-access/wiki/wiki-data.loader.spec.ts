import { HttpRequest } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { isTransferable } from '@core';
import {
  WIKI_DATA_LOADER,
  WikiDataResponseError,
  createFileWikiDataLoader,
} from './wiki-data.loader';

describe('the loader of the browser', () => {
  const answer = (response: Response) => {
    const fetch = vi.fn(() => Promise.resolve(response));
    vi.stubGlobal('fetch', fetch);
    return fetch;
  };

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('fetches the static file', async () => {
    const fetch = answer(new Response('{"items":[]}'));

    await expect(TestBed.inject(WIKI_DATA_LOADER).load()).resolves.toEqual({ items: [] });
    expect(fetch).toHaveBeenCalledWith('/wiki/wiki-data.json');
  });

  it('rejects a response that is not a success, with its status', async () => {
    answer(new Response('', { status: 404 }));

    const loading = TestBed.inject(WIKI_DATA_LOADER).load();

    await expect(loading).rejects.toThrow(new WikiDataResponseError(404));
    await expect(loading).rejects.toMatchObject({ status: 404 });
  });
});

describe('createFileWikiDataLoader', () => {
  const files: Partial<Record<string, string>> = { second: '{"from":"second"}', broken: '{' };
  const read = vi.fn((path: string) => {
    const content = files[path];
    return content === undefined
      ? Promise.reject(new Error(`no ${path}`))
      : Promise.resolve(content);
  });

  beforeEach(() => {
    read.mockClear();
  });

  it('parses the first file it can read', async () => {
    const loader = createFileWikiDataLoader(read, ['first', 'second', 'third']);

    await expect(loader.load()).resolves.toEqual({ from: 'second' });
    expect(read.mock.calls).toEqual([['first'], ['second']]);
  });

  it('does not hide a file that is not JSON behind the next one', async () => {
    const loader = createFileWikiDataLoader(read, ['broken', 'second']);

    await expect(loader.load()).rejects.toThrow(SyntaxError);
    expect(read).toHaveBeenCalledTimes(1);
  });

  it('fails when no file can be read, with the last failure as the cause', async () => {
    const loader = createFileWikiDataLoader(read, ['first', 'third']);

    await expect(loader.load()).rejects.toMatchObject({
      message: 'The wiki data file could not be read',
      cause: new Error('no third'),
    });
  });
});

describe('the transfer cache', () => {
  it('never carries the wiki data inside a page', () => {
    expect(isTransferable(new HttpRequest('GET', '/wiki/wiki-data.json'))).toBe(false);
  });
});
