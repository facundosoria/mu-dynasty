import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SearchIndexService } from './search-index.service';
import { buildIndex } from './search.testing';

const INDEX = 'search-index.abc.json';

function setup() {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  const service = TestBed.inject(SearchIndexService);
  const http = TestBed.inject(HttpTestingController);
  const serve = async (): Promise<void> => {
    http.expectOne('/search/manifest.json').flush({ index: INDEX, documents: 1 });
    await Promise.resolve();
    http.expectOne(`/search/${INDEX}`).flush(JSON.stringify(buildIndex()));
  };
  const loaded = async (): Promise<void> => {
    const loading = service.load();
    await serve();
    await loading;
  };
  return { service, http, serve, loaded };
}

describe('SearchIndexService', () => {
  it('finds nothing before the index arrives', () => {
    expect(setup().service.search('dragon')).toEqual([]);
  });

  it('downloads the manifest and then the index it names, only once', async () => {
    const { service, http, serve } = setup();

    const first = service.load();
    const second = service.load();
    await serve();
    await first;
    await service.load();

    http.verify();
    expect(second).toBe(first);
  });

  it('returns what a result shows, with the words that matched', async () => {
    const { service, loaded } = setup();
    await loaded();

    expect(service.search('dragn armr')[0]).toEqual({
      id: 'item:dragon-armor',
      type: 'item',
      title: 'Dragon Armor',
      subtitle: 'item',
      url: '/item/dragon-armor',
      icon: '/img/items/item_8_1_0.png',
      cells: { width: 2, height: 3 },
      terms: ['dragon', 'armor'],
    });
    expect(service.search('warrior')[0]).not.toHaveProperty('icon');
  });

  it('answers the same with and without accents', async () => {
    const { service, loaded } = setup();
    await loaded();

    expect(service.search('informacion')).toHaveLength(1);
    expect(service.search('INFORMACIÓN')).toEqual(service.search('informacion'));
  });

  it('tries again after a failed download', async () => {
    const { service, http, loaded } = setup();
    const failed = service.load();
    http.expectOne('/search/manifest.json').flush('', { status: 500, statusText: 'Error' });
    await expect(failed).rejects.toThrow();

    await loaded();

    expect(service.search('warrior')).toHaveLength(1);
  });
});
