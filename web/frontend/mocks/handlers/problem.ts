import { HttpResponse } from 'msw';
import type { ProblemDetail } from '../../src/app/data-access/models';
import { buildProblemDetail } from '../../src/testing/factories';

/** A ProblemDetail answer with the media type and cache policy of the contract. */
export function problemResponse(overrides: Partial<ProblemDetail> = {}): HttpResponse<string> {
  const problem = buildProblemDetail(overrides);
  return new HttpResponse(JSON.stringify(problem), {
    status: problem.status,
    headers: { 'Content-Type': 'application/problem+json' },
  });
}
