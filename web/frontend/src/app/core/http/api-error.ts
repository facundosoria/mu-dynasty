import type { Problem } from '@shared/util';

/** Every failed request reaches the screens as one of these. */
export class ApiError extends Error {
  override readonly name = 'ApiError';

  constructor(readonly problem: Problem) {
    super(problem.title);
  }
}
