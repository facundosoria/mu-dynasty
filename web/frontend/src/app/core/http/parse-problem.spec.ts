import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { buildProblemDetail } from '../../../testing/factories';
import { parseProblem } from './parse-problem';

function response(
  status: number,
  error: unknown,
  headers: Record<string, string> = { 'content-type': 'application/problem+json' },
): HttpErrorResponse {
  return new HttpErrorResponse({ status, error, headers: new HttpHeaders(headers) });
}

describe('parseProblem', () => {
  it('reads a ProblemDetail with its extensions and field errors', () => {
    const detail = buildProblemDetail({
      status: 409,
      code: 'login-name-taken',
      title: 'Ese usuario ya existe',
      detail: 'Elegí otro.',
      traceId: 'trace',
    });
    const fieldError = { field: 'loginName', code: 'pattern', message: 'Solo letras.' };

    const problem = parseProblem(
      response(409, { ...detail, errors: [fieldError, null], suggestions: ['neo2'] }),
    );

    expect(problem).toEqual({
      kind: 'conflict',
      status: 409,
      code: 'login-name-taken',
      title: 'Ese usuario ya existe',
      detail: 'Elegí otro.',
      traceId: 'trace',
      fieldErrors: [fieldError],
      retryAfterSeconds: null,
      extensions: { suggestions: ['neo2'] },
    });
  });

  it.each([
    [400, 'validation'],
    [404, 'not-found'],
    [422, 'validation'],
    [429, 'rate-limited'],
    [500, 'unexpected'],
    [503, 'unavailable'],
  ] as const)('classifies a problem with status %i as %s', (status, kind) => {
    expect(parseProblem(response(status, { code: 'x' })).kind).toBe(kind);
  });

  it('reads a problem that arrives as text, with the seconds to wait', () => {
    const problem = parseProblem(response(429, '{"code":"rate-limited"}', { 'retry-after': '30' }));

    expect([problem.code, problem.retryAfterSeconds, problem.detail]).toEqual([
      'rate-limited',
      30,
      null,
    ]);
  });

  it.each([
    [502, '<html>Bad gateway</html>', 'unavailable'],
    [500, { message: 'boom' }, 'unexpected'],
    [404, null, 'unexpected'],
  ] as const)('makes a generic problem of a %i that is not one', (status, body, kind) => {
    const problem = parseProblem(response(status, body, { 'content-type': 'text/html' }));

    expect([problem.kind, problem.code, problem.status]).toEqual([kind, kind, status]);
  });

  it('describes a request without a response as a network problem', () => {
    const problem = parseProblem(response(0, new ProgressEvent('error'), {}));

    expect([problem.kind, problem.code, problem.status]).toEqual(['network', 'network', 0]);
  });
});
