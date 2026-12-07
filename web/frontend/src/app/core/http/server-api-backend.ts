import { PlatformLocation } from '@angular/common';
import {
  FetchBackend,
  HttpBackend,
  type HttpHandlerFn,
  type HttpEvent,
  type HttpInterceptorFn,
  type HttpRequest,
} from '@angular/common/http';
import { Injector, type Provider, inject, runInInjectionContext } from '@angular/core';
import type { Observable } from 'rxjs';
import { API_BASE_URL } from '../config/api-base-url';
import { prefixApiUrl } from './api-base-url.interceptor';

/**
 * Sends `/api` requests to the internal address of the API. By now Angular may have made a
 * relative address absolute with the origin of the page, so that origin is removed first.
 */
export const apiOriginInterceptor: HttpInterceptorFn = (request, next) => {
  const { protocol, hostname, port } = inject(PlatformLocation);
  const origin = `${protocol}//${hostname}${port ? `:${port}` : ''}`;
  const relative = request.url.startsWith(`${origin}/`)
    ? request.clone({ url: request.url.slice(origin.length) })
    : request;
  return next(prefixApiUrl(relative, inject(API_BASE_URL)));
};

class ServerApiBackend extends HttpBackend {
  constructor(private readonly chain: HttpHandlerFn) {
    super();
  }

  override handle(request: HttpRequest<unknown>): Observable<HttpEvent<unknown>> {
    return this.chain(request);
  }
}

/**
 * The HTTP backend of the server render. Its interceptors run after every other one, the
 * transfer cache included, so what they change does not change the key of a response.
 */
export function provideServerApiBackend(...interceptors: HttpInterceptorFn[]): Provider[] {
  return [
    FetchBackend,
    {
      provide: HttpBackend,
      useFactory: (): HttpBackend => {
        const injector = inject(Injector);
        const fetchBackend = inject(FetchBackend);
        const chain = [apiOriginInterceptor, ...interceptors].reduceRight<HttpHandlerFn>(
          (next, interceptor) => (request) =>
            runInInjectionContext(injector, () => interceptor(request, next)),
          (request) => fetchBackend.handle(request),
        );
        return new ServerApiBackend(chain);
      },
    },
  ];
}
