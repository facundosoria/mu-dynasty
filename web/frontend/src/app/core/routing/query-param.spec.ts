import { Location } from '@angular/common';
import { SpyLocation, provideLocationMocks } from '@angular/common/testing';
import { Component, type WritableSignal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { booleanCodec, enumCodec, intCodec, queryParam, stringCodec } from './query-param';

@Component({ template: '' })
class Page {
  readonly text = queryParam('q', stringCodec);
  readonly page = queryParam('page', intCodec(1, 10, 1));
  readonly tab = queryParam('tab', enumCodec(['players', 'guilds'], 'players'));
  readonly online = queryParam('online', booleanCodec);
}

async function open(url: string) {
  TestBed.configureTestingModule({
    providers: [provideRouter([{ path: 'list', component: Page }]), provideLocationMocks()],
  });
  const harness = await RouterTestingHarness.create();
  const page = await harness.navigateByUrl(url, Page);
  const location = TestBed.inject(Location);
  if (!(location instanceof SpyLocation)) throw new Error('The location is not the mock one');
  /** The write navigates in a microtask; the navigation then has to end. */
  const settle = async (): Promise<void> => {
    await new Promise((resolve) => setTimeout(resolve));
    await harness.fixture.whenStable();
  };
  const written = async <T>(signal: WritableSignal<T>, value: T): Promise<string> => {
    signal.set(value);
    await settle();
    return location.path();
  };
  return { harness, page, location, written, settle };
}

describe('queryParam', () => {
  it('writes without moving the scroll of the page', async () => {
    const { page, settle } = await open('/list');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate');

    page.text.set('elf');
    await settle();

    expect(navigate.mock.calls[0]?.[1]).toMatchObject({ scroll: 'manual', replaceUrl: true });
  });

  it('reads each parameter with its codec', async () => {
    const { page } = await open('/list?q=elf&page=3&tab=guilds&online=true');

    expect([page.text(), page.page(), page.tab(), page.online()]).toEqual([
      'elf',
      3,
      'guilds',
      true,
    ]);
  });

  it.each(['', '?page=0&tab=other&online=1', '?page=11', '?page=2.5', '?page=abc'])(
    'falls back for «%s»',
    async (query) => {
      const { page } = await open(`/list${query}`);

      expect([page.text(), page.page(), page.tab(), page.online()]).toEqual([
        '',
        1,
        'players',
        false,
      ]);
    },
  );

  it('writes to the URL without adding history', async () => {
    const { page, location, written } = await open('/list');
    location.urlChanges.length = 0;

    expect(await written(page.text, 'dk')).toBe('/list?q=dk');
    expect(page.text()).toBe('dk');
    expect(location.urlChanges).toEqual(['replace: /list?q=dk']);
  });

  it('removes the parameter for the default value', async () => {
    const { page, written } = await open('/list?q=a&page=2&tab=guilds&online=true');

    await written(page.text, '');
    await written(page.page, 1);
    await written(page.tab, 'players');

    expect(await written(page.online, false)).toBe('/list');
  });

  it('keeps every parameter written in the same task', async () => {
    const { page, location, settle } = await open('/list?q=a');

    page.tab.set('guilds');
    page.page.update((current) => current + 1);
    await settle();

    expect(location.path()).toBe('/list?q=a&tab=guilds&page=2');
    expect(page.page()).toBe(2);
  });

  it('follows the URL when it changes', async () => {
    const { page, harness } = await open('/list?q=a');

    await harness.navigateByUrl('/list?q=b');

    expect(page.text()).toBe('b');
  });
});
