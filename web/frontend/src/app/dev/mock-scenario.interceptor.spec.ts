import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { REQUEST } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { mockScenarioInterceptor } from './mock-scenario.interceptor';

function forwarded(incoming: Request | null): string | null {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(withInterceptors([mockScenarioInterceptor])),
      provideHttpClientTesting(),
      { provide: REQUEST, useValue: incoming },
    ],
  });
  TestBed.inject(HttpClient).get('/api/launch').subscribe();
  return TestBed.inject(HttpTestingController)
    .expectOne('/api/launch')
    .request.headers.get('Cookie');
}

/** A `Request` of the browser refuses a cookie header, so a stand-in carries it. */
const incoming = (cookie: string): Request =>
  ({ headers: { get: () => cookie } }) as unknown as Request;

describe('mockScenarioInterceptor', () => {
  it('forwards the mock cookies and nothing else', () => {
    const cookie = 'session=secret; mu_scenario=live; mu_launch_at=1';

    expect(forwarded(incoming(cookie))).toBe('mu_scenario=live; mu_launch_at=1');
  });

  it.each([
    ['without mock cookies', incoming('other=1')],
    ['outside a server render', null],
  ])('adds nothing %s', (_case, request) => {
    expect(forwarded(request)).toBeNull();
  });
});
