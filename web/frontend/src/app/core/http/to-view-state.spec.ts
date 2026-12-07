import { provideHttpClient, withInterceptors, httpResource } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ConnectivityService } from '../platform/connectivity.service';
import { problemInterceptor } from './problem.interceptor';
import { toViewState } from './to-view-state';

const online = signal(true);

function setup() {
  online.set(true);
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(withInterceptors([problemInterceptor])),
      provideHttpClientTesting(),
      { provide: ConnectivityService, useValue: { online } },
    ],
  });
  const backend = TestBed.inject(HttpTestingController);
  const { resource, state } = TestBed.runInInjectionContext(() => {
    const list = httpResource<string[]>(() => '/api/list');
    return { resource: list, state: toViewState(list, { isEmpty: (value) => !value.length }) };
  });
  TestBed.tick();
  const settle = () => TestBed.inject(ApplicationRef).whenStable();
  const answer = async (body: string[]): Promise<void> => {
    backend.expectOne('/api/list').flush(body);
    await settle();
  };
  const fail = async (status: number): Promise<void> => {
    const request = backend.expectOne('/api/list');
    if (status === 0) request.error(new ProgressEvent('error'));
    else request.flush(null, { status, statusText: 'x' });
    await settle();
  };
  return { resource, state, backend, answer, fail };
}

describe('toViewState', () => {
  it('is loading while there is no value', () => {
    expect(setup().state()).toEqual({ status: 'loading' });
  });

  it('is ready with a value', async () => {
    const { state, answer } = setup();

    await answer(['a']);

    expect(state()).toEqual({ status: 'ready', value: ['a'], refreshing: false });
  });

  it('is empty when the value says so', async () => {
    const { state, answer } = setup();

    await answer([]);

    expect(state()).toEqual({ status: 'empty' });
  });

  it('is an error with the problem of a failed request', async () => {
    const { state, fail } = setup();

    await fail(500);

    expect(state()).toMatchObject({ status: 'error', problem: { status: 500 } });
  });

  it('is offline when there was no response', async () => {
    const { state, fail } = setup();

    await fail(0);

    expect(state()).toEqual({ status: 'offline' });
  });

  it('is offline when a request fails without a connection', async () => {
    const { state, fail } = setup();
    online.set(false);

    await fail(500);

    expect(state()).toEqual({ status: 'offline' });
  });

  it('treats an answer that cannot be read as an unexpected error', async () => {
    const { state, backend } = setup();

    backend.expectOne('/api/list').error(new ProgressEvent('error'), { status: 200 });
    await TestBed.inject(ApplicationRef).whenStable();

    expect(state()).toMatchObject({ status: 'error' });
  });

  it('keeps the previous content on screen while reloading', async () => {
    const { resource, state, answer } = setup();
    await answer(['a']);

    resource.reload();
    TestBed.tick();

    expect(state()).toEqual({ status: 'ready', value: ['a'], refreshing: true });
    await answer(['b']);
    expect(state()).toEqual({ status: 'ready', value: ['b'], refreshing: false });
  });

  it('asks again for a failed resource when the connection comes back', async () => {
    const { state, fail, answer } = setup();
    online.set(false);
    TestBed.tick();
    await fail(0);

    online.set(true);
    TestBed.tick();
    await answer(['back']);

    expect(state()).toMatchObject({ status: 'ready', value: ['back'] });
  });
});
