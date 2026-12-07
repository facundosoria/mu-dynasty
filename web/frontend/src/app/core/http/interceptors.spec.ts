import { HttpClient, HttpRequest, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { PLATFORM_ID, type Provider } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../config/api-base-url';
import { apiBaseUrlInterceptor } from './api-base-url.interceptor';
import { ApiError } from './api-error';
import { isTransferable } from './is-transferable';
import { problemInterceptor } from './problem.interceptor';
import { retryInterceptor } from './retry.interceptor';

function setup(providers: Provider[] = []): [HttpClient, HttpTestingController] {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(
        withInterceptors([apiBaseUrlInterceptor, retryInterceptor, problemInterceptor]),
      ),
      provideHttpClientTesting(),
      ...providers,
    ],
  });
  return [TestBed.inject(HttpClient), TestBed.inject(HttpTestingController)];
}

const UNAVAILABLE = { status: 503, statusText: 'Service Unavailable' };

describe('apiBaseUrlInterceptor', () => {
  const base = { provide: API_BASE_URL, useValue: 'https://api.example' };

  it('puts the base address in front of API requests only', () => {
    const [http, backend] = setup([base]);

    http.get('/api/launch').subscribe();
    http.get('/wiki/wiki-data.json').subscribe();

    backend.expectOne('https://api.example/api/launch');
    backend.expectOne('/wiki/wiki-data.json');
  });

  it('leaves the address to the server backend while rendering', () => {
    const [http, backend] = setup([base, { provide: PLATFORM_ID, useValue: 'server' }]);

    http.get('/api/launch').subscribe();

    backend.expectOne('/api/launch');
  });
});

describe('retryInterceptor', () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('tries a read twice more, after 300 and 900 ms', async () => {
    const [http, backend] = setup();
    const result = firstValueFrom(http.get('/api/news'));

    backend.expectOne('/api/news').flush(null, UNAVAILABLE);
    vi.advanceTimersByTime(299);
    backend.expectNone('/api/news');
    vi.advanceTimersByTime(1);
    backend.expectOne('/api/news').error(new ProgressEvent('error'));
    vi.advanceTimersByTime(900);
    backend.expectOne('/api/news').flush({ ok: true });

    await expect(result).resolves.toEqual({ ok: true });
  });

  it('gives up after the second retry', async () => {
    const [http, backend] = setup();
    const result = firstValueFrom(http.get('/api/news')).catch((error: unknown) => error);

    for (const wait of [300, 900, 0]) {
      backend.expectOne('/api/news').flush(null, UNAVAILABLE);
      vi.advanceTimersByTime(wait);
    }

    expect(await result).toBeInstanceOf(ApiError);
  });

  it.each([
    ['a POST', 'POST', 503],
    ['a missing resource', 'GET', 404],
    ['a server error', 'GET', 500],
  ])('does not repeat %s', async (_case, method, status) => {
    const [http, backend] = setup();
    const result = firstValueFrom(http.request(method, '/api/x')).catch(() => 'failed');

    backend.expectOne('/api/x').flush(null, { status, statusText: 'x' });
    vi.advanceTimersByTime(2000);

    backend.expectNone('/api/x');
    expect(await result).toBe('failed');
  });
});

describe('problemInterceptor', () => {
  it('gives the user texts and keeps the detail of the server apart', async () => {
    const [http, backend] = setup();
    const result = firstValueFrom(http.post('/api/accounts', {})).catch((error: unknown) => error);

    backend
      .expectOne('/api/accounts')
      .flush(
        { code: 'rate-limited', title: 'Too many', detail: 'internal' },
        { status: 429, statusText: 'x' },
      );
    const error = (await result) as ApiError;

    expect(error).toBeInstanceOf(ApiError);
    expect(error.problem.title).toBe('Hiciste demasiados pedidos');
    expect(error.problem.detail).toBe('Esperá un momento y probá de nuevo.');
    expect(error.problem.extensions['serverDetail']).toBe('internal');
    expect(error.message).toBe(error.problem.title);
  });
});

describe('isTransferable', () => {
  it.each([
    ['/api/launch', false],
    ['/api/server/status', false],
    ['http://localhost:4000/api/launch', false],
    ['/api/site', true],
    ['/api/server/facts', true],
  ])('answers for %s: %s', (url, expected) => {
    expect(isTransferable(new HttpRequest('GET', url))).toBe(expected);
  });
});
