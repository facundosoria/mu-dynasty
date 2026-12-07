import { InjectionToken } from '@angular/core';

export const WIKI_DATA_PATH = '/wiki/wiki-data.json';

/** Where the parsed, not yet validated, wiki data comes from. */
export interface WikiDataLoader {
  load(): Promise<unknown>;
}

/** A response that arrived but is not the data. */
export class WikiDataResponseError extends Error {
  constructor(readonly status: number) {
    super(`${WIKI_DATA_PATH} answered with status ${String(status)}`);
    this.name = 'WikiDataResponseError';
  }
}

/** The loader of the browser. A request that gets no response rejects with a `TypeError`. */
async function fetchWikiData(): Promise<unknown> {
  const response = await fetch(WIKI_DATA_PATH);
  if (!response.ok) throw new WikiDataResponseError(response.status);
  return response.json() as Promise<unknown>;
}

export const WIKI_DATA_LOADER = new InjectionToken<WikiDataLoader>('WIKI_DATA_LOADER', {
  providedIn: 'root',
  factory: () => ({ load: fetchWikiData }),
});

/**
 * The loader of the server render: the first of the files that can be read. The reader comes
 * from the server configuration, so no Node module reaches the browser bundle.
 */
export function createFileWikiDataLoader<TPath>(
  read: (path: TPath) => Promise<string>,
  paths: readonly TPath[],
): WikiDataLoader {
  return {
    async load(): Promise<unknown> {
      let failure: unknown;
      for (const path of paths) {
        let content: string;
        try {
          content = await read(path);
        } catch (error) {
          failure = error;
          continue;
        }
        return JSON.parse(content) as unknown;
      }
      throw new Error('The wiki data file could not be read', { cause: failure });
    },
  };
}
