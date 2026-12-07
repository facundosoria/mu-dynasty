/** Opens the screens of the wiki over the real data of the repository. Only for specs. */
import { Location } from '@angular/common';
import { provideLocationMocks } from '@angular/common/testing';
import { RESPONSE_INIT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { WIKI_DATA_LOADER, type WikiDataLoader } from '@data-access/wiki';
import { readWikiJson } from './domain/real-data.testing';
import wikiRoutes from './wiki.routes';

export interface WikiScreenHandle {
  readonly harness: RouterTestingHarness;
  /** The address, with its query. */
  address(): string;
  /** Waits for the deferred blocks, the navigations and what they redraw. */
  settle(): Promise<void>;
  go(url: string): Promise<void>;
  readonly response: ResponseInit;
}

const ROUNDS = 4;

export async function openWiki(
  url: string,
  load: WikiDataLoader['load'] = () => Promise.resolve(readWikiJson()),
): Promise<WikiScreenHandle> {
  Object.assign(globalThis, {
    IntersectionObserver: class {
      observe(): void {
        // Nothing ever comes into view: the deferred groups keep their places.
      }
      unobserve(): void {
        // Nothing to forget.
      }
      disconnect(): void {
        // Nothing to release.
      }
    },
  });
  const response: ResponseInit = {};
  TestBed.configureTestingModule({
    providers: [
      provideRouter([{ path: 'wiki', children: wikiRoutes }]),
      provideLocationMocks(),
      { provide: WIKI_DATA_LOADER, useValue: { load } },
      { provide: RESPONSE_INIT, useValue: response },
    ],
  });
  const harness = await RouterTestingHarness.create();
  const location = TestBed.inject(Location);
  const settle = async (): Promise<void> => {
    for (let round = 0; round < ROUNDS; round += 1) {
      await new Promise((resolve) => setTimeout(resolve));
      harness.fixture.detectChanges();
      await harness.fixture.whenStable();
    }
  };
  const go = async (next: string): Promise<void> => {
    await harness.navigateByUrl(next);
    await settle();
  };
  await go(url);
  return { harness, address: () => location.path(true), settle, go, response };
}
