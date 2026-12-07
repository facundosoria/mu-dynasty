import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { buildServerStatus, buildSiteSettings } from '../../../testing/factories';
import { SiteStore } from '../site/site.store';
import { STATUS_POLL_MS, ServerStatusStore } from './server-status.store';

function configure(): HttpTestingController {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  return TestBed.inject(HttpTestingController);
}

async function settle(): Promise<void> {
  await vi.advanceTimersByTimeAsync(0);
  TestBed.tick();
}

describe('root stores', () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('reports the server and asks again every thirty seconds', async () => {
    const backend = configure();
    const store = TestBed.inject(ServerStatusStore);
    expect([store.status(), store.isOnline(), store.playersOnline()]).toEqual([null, false, 0]);
    TestBed.tick();

    backend.expectOne('/api/server/status').flush(buildServerStatus({ playersOnline: 12 }));
    await settle();
    expect([store.isOnline(), store.playersOnline()]).toEqual([true, 12]);

    await vi.advanceTimersByTimeAsync(STATUS_POLL_MS);
    TestBed.tick();
    TestBed.tick();
    backend.expectOne('/api/server/status').flush(buildServerStatus({ state: 'offline' }));
    await settle();
    expect(store.status()?.state).toBe('offline');

    store.reload();
    TestBed.tick();
    backend.expectOne('/api/server/status');
  });

  it('exposes the settings of the site', async () => {
    const backend = configure();
    const store = TestBed.inject(SiteStore);
    const settings = buildSiteSettings();
    expect([store.tagline(), store.community(), store.announcement(), store.features()]).toEqual([
      null,
      null,
      null,
      null,
    ]);
    expect(store.turnstileSiteKey()).toBeNull();
    TestBed.tick();

    backend.expectOne('/api/site').flush(settings);
    await settle();

    expect(store.tagline()).toBe(settings.tagline);
    expect(store.community()).toEqual(settings.community);
    expect(store.announcement()).toEqual(settings.announcement);
    expect(store.features()).toEqual(settings.features);
    expect(store.turnstileSiteKey()).toBe(settings.turnstileSiteKey);
    store.reload();
    TestBed.tick();
    backend.expectOne('/api/site');
  });
});
