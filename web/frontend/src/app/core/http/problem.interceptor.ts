import { HttpErrorResponse, type HttpInterceptorFn } from '@angular/common/http';
import type { Problem } from '@shared/util';
import { catchError, throwError } from 'rxjs';
import { problemMessage } from '../errors/problem-messages';
import { ApiError } from './api-error';
import { parseProblem } from './parse-problem';

/**
 * Replaces the texts of the server with the ones written for the user, so a component can
 * show a problem without knowing the codes. The original detail stays in the extensions.
 */
export function withUserTexts(problem: Problem): Problem {
  const { title, action } = problemMessage(problem);
  return {
    ...problem,
    title,
    detail: action,
    extensions: { ...problem.extensions, serverDetail: problem.detail },
  };
}

export const problemInterceptor: HttpInterceptorFn = (request, next) =>
  next(request).pipe(
    catchError((error: unknown) =>
      throwError(() =>
        error instanceof HttpErrorResponse
          ? new ApiError(withUserTexts(parseProblem(error)))
          : error,
      ),
    ),
  );
