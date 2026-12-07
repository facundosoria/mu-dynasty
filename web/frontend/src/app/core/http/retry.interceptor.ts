import { HttpErrorResponse, type HttpInterceptorFn } from '@angular/common/http';
import { retry, throwError, timer } from 'rxjs';
import { ApiError } from './api-error';

export const RETRY_DELAYS_MS: readonly number[] = [300, 900];
/** No response, or a gateway that could not reach the service. */
const TRANSIENT_STATUSES = new Set([0, 502, 503, 504]);

function isTransient(error: unknown): boolean {
  if (error instanceof ApiError) return TRANSIENT_STATUSES.has(error.problem.status);
  return error instanceof HttpErrorResponse && TRANSIENT_STATUSES.has(error.status);
}

/** Tries a failed read twice more. A request that changes something is never repeated. */
export const retryInterceptor: HttpInterceptorFn = (request, next) => {
  if (request.method !== 'GET') return next(request);
  return next(request).pipe(
    retry({
      count: RETRY_DELAYS_MS.length,
      delay: (error: unknown, attempt) =>
        isTransient(error) ? timer(RETRY_DELAYS_MS[attempt - 1] ?? 0) : throwError(() => error),
    }),
  );
};
