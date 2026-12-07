import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { buildLaunch } from '../../../testing/factories';
import type { Launch } from '../models';
import { LaunchStore } from './launch.store';

const CLIENT_NOW = Date.parse('2027-01-15T00:00:00Z');

/** The server clock runs one hour ahead of the one of the browser. */
async function setup(launch: Partial<Launch> = {}) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting()],
  });
  const store = TestBed.inject(LaunchStore);
  TestBed.tick();
  TestBed.inject(HttpTestingController)
    .expectOne('/api/launch')
    .flush(
      buildLaunch({
        serverTime: '2027-01-15T01:00:00Z',
        opensAt: '2027-01-15T01:00:10Z',
        confirmed: true,
        ...launch,
      }),
    );
  // `whenStable` waits for real timers, so the microtasks are flushed by hand.
  await vi.advanceTimersByTimeAsync(0);
  TestBed.tick();
  const pass = async (ms: number): Promise<void> => {
    await vi.advanceTimersByTimeAsync(ms);
    TestBed.tick();
  };
  return { store, pass, app: TestBed.inject(ApplicationRef) };
}

describe('LaunchStore', () => {
  beforeEach(() => {
    vi.useFakeTimers({ now: CLIENT_NOW });
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('is in pre-launch and counts nothing before the answer', () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const store = TestBed.inject(LaunchStore);

    expect(store.viewState()).toEqual({ status: 'loading' });
    expect([store.phase(), store.opensAt(), store.confirmed(), store.timeZone()]).toEqual([
      'pre-launch',
      null,
      false,
      null,
    ]);
    expect(store.remaining().seconds).toBe(0);
  });

  it('counts down with the clock of the server, not the one of the browser', async () => {
    const { store } = await setup();

    expect(store.now()).toBe(Date.parse('2027-01-15T01:00:00Z'));
    expect(store.remaining()).toEqual({ days: 0, hours: 0, minutes: 0, seconds: 10 });
    expect(store.timeZone()).toBe('America/Argentina/Buenos_Aires');
  });

  it('goes live by itself when a confirmed opening arrives', async () => {
    const { store, pass } = await setup();

    await pass(9000);
    expect(store.phase()).toBe('pre-launch');
    await pass(1000);

    expect(store.phase()).toBe('live');
    expect(store.remaining().seconds).toBe(0);
  });

  it('never changes by itself while the date is not confirmed', async () => {
    const { store, pass } = await setup({ confirmed: false });

    await pass(60_000);

    expect(store.phase()).toBe('pre-launch');
  });

  it('takes the phase the server declares', async () => {
    const { store } = await setup({ confirmed: false, phase: 'live' });

    expect(store.phase()).toBe('live');
  });

  it('asks again on reload and keeps what it shows meanwhile', async () => {
    const { store } = await setup();

    store.reload();
    TestBed.tick();

    TestBed.inject(HttpTestingController).expectOne('/api/launch');
    expect(store.viewState()).toMatchObject({ status: 'ready', refreshing: true });
  });
});
