import type { HttpInterceptorFn } from '@angular/common/http';
import { REQUEST, inject } from '@angular/core';

/** The cookies of the mock server: the scenario and the countdown of the visit. */
const MOCK_COOKIES = ['mu_scenario', 'mu_launch_at'];

/**
 * While rendering on the server, hands the mock cookies of the visitor to the mock server,
 * so the render shows the chosen scenario.
 */
export const mockScenarioInterceptor: HttpInterceptorFn = (request, next) => {
  const header = inject(REQUEST, { optional: true })?.headers.get('cookie') ?? '';
  const cookies = header
    .split(';')
    .map((pair) => pair.trim())
    .filter((pair) => MOCK_COOKIES.some((name) => pair.startsWith(`${name}=`)));
  return next(
    cookies.length > 0 ? request.clone({ setHeaders: { Cookie: cookies.join('; ') } }) : request,
  );
};
