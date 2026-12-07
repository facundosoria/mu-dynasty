import type { HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { API_BASE_URL } from '../config/api-base-url';
import { injectIsServer } from '../platform/is-server';

const API_PATH = /^\/api(\/|\?|$)/;

/** Puts the base address in front of a relative `/api` request. */
export function prefixApiUrl(request: HttpRequest<unknown>, base: string): HttpRequest<unknown> {
  return API_PATH.test(request.url) ? request.clone({ url: base + request.url }) : request;
}

/**
 * Addresses the API from the browser. On the server it lets the request through: the address
 * has to change below the transfer cache, so both sides store a response under the same key
 * (see `provideServerApiBackend`).
 */
export const apiBaseUrlInterceptor: HttpInterceptorFn = (request, next) =>
  injectIsServer() ? next(request) : next(prefixApiUrl(request, inject(API_BASE_URL)));
