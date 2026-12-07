import type { HttpErrorResponse } from '@angular/common/http';
import type { FieldProblem, Problem, ProblemKind } from '@shared/util';

const PROBLEM_MEDIA_TYPE = 'application/problem+json';
const STANDARD_MEMBERS = new Set([
  'type',
  'title',
  'status',
  'code',
  'detail',
  'instance',
  'traceId',
  'errors',
]);
const UNAVAILABLE_STATUSES = new Set([502, 503, 504]);
const KIND_BY_STATUS: Partial<Record<number, ProblemKind>> = {
  400: 'validation',
  404: 'not-found',
  409: 'conflict',
  422: 'validation',
  429: 'rate-limited',
  502: 'unavailable',
  503: 'unavailable',
  504: 'unavailable',
};

type Members = Record<string, unknown>;

function isObject(value: unknown): value is Members {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function fromJson(text: string): unknown {
  try {
    return JSON.parse(text) as unknown;
  } catch {
    return null;
  }
}

/** The body of a ProblemDetail, or null when the response is something else. */
function problemBody(response: HttpErrorResponse): Members | null {
  const raw: unknown = response.error;
  const body = typeof raw === 'string' ? fromJson(raw) : raw;
  if (!isObject(body)) return null;
  const declared = response.headers.get('content-type')?.includes(PROBLEM_MEDIA_TYPE) ?? false;
  return declared || typeof body['code'] === 'string' ? body : null;
}

function text(value: unknown): string | null {
  return typeof value === 'string' && value !== '' ? value : null;
}

function isFieldProblem(value: unknown): value is FieldProblem {
  return (
    isObject(value) &&
    typeof value['field'] === 'string' &&
    typeof value['code'] === 'string' &&
    typeof value['message'] === 'string'
  );
}

function retryAfter(response: HttpErrorResponse): number | null {
  const seconds = Number(response.headers.get('retry-after') ?? Number.NaN);
  return Number.isInteger(seconds) && seconds >= 0 ? seconds : null;
}

/** A problem for an error that did not come with a ProblemDetail. */
export function genericProblem(status: number): Problem {
  let kind: ProblemKind = 'unexpected';
  if (status === 0) kind = 'network';
  else if (UNAVAILABLE_STATUSES.has(status)) kind = 'unavailable';
  return {
    kind,
    status,
    code: kind,
    title: '',
    detail: null,
    traceId: null,
    fieldErrors: [],
    retryAfterSeconds: null,
    extensions: {},
  };
}

/** Turns a failed response into a problem, with the texts the server sent. */
export function parseProblem(response: HttpErrorResponse): Problem {
  const generic = {
    ...genericProblem(response.status),
    retryAfterSeconds: retryAfter(response),
  };
  const body = response.status === 0 ? null : problemBody(response);
  if (!body) return generic;
  const errors = Array.isArray(body['errors']) ? body['errors'] : [];
  return {
    ...generic,
    kind: KIND_BY_STATUS[response.status] ?? 'unexpected',
    code: text(body['code']) ?? generic.code,
    title: text(body['title']) ?? '',
    detail: text(body['detail']),
    traceId: text(body['traceId']),
    fieldErrors: errors.filter(isFieldProblem),
    extensions: Object.fromEntries(
      Object.entries(body).filter(([member]) => !STANDARD_MEMBERS.has(member)),
    ),
  };
}
