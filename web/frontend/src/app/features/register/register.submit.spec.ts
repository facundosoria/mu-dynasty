import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { parseProblem } from '@core';
import type { ProblemDetail } from '@data-access/models';
import type { Problem } from '@shared/util';
import {
  buildFieldError,
  buildLoginNameTakenProblem,
  buildProblemDetail,
  buildValidationProblemDetail,
} from '../../../testing/factories';
import { EMPTY_REGISTER_FORM, type RegisterFormModel } from './register.form';
import { createAttemptKeys, toCreateAccountBody, toFormOutcome } from './register.submit';

function problemOf(body: ProblemDetail, retryAfter?: string): Problem {
  const headers = new HttpHeaders(retryAfter ? { 'retry-after': retryAfter } : {});
  return parseProblem(new HttpErrorResponse({ status: body.status, error: body, headers }));
}

const of = (code: ProblemDetail['code'], status: number, retryAfter?: string): Problem =>
  problemOf(buildProblemDetail({ code, status }), retryAfter);

const NETWORK = parseProblem(new HttpErrorResponse({ status: 0 }));

describe('toFormOutcome', () => {
  it('puts each error of the validation next to its field', () => {
    const problem = problemOf(
      buildValidationProblemDetail({
        errors: [
          buildFieldError({ field: 'email', message: 'Ese email no.' }),
          buildFieldError({ field: 'turnstileToken', message: 'Falta el desafío.' }),
        ],
      }),
    );

    expect(toFormOutcome(problem)).toEqual({
      kind: 'fields',
      fields: [{ field: 'email', kind: 'server', message: 'Ese email no.' }],
      notice: 'Falta el desafío.',
      suggestions: [],
    });
  });

  it('keeps the notice empty when every error has a field', () => {
    const problem = problemOf(buildValidationProblemDetail());

    expect(toFormOutcome(problem)).toMatchObject({ notice: null });
  });

  it('says something when the validation names nothing', () => {
    const problem = problemOf(buildValidationProblemDetail({ errors: [] }));

    expect(toFormOutcome(problem)).toMatchObject({
      fields: [],
      notice: 'Corregí los campos marcados.',
    });
  });

  it('offers the suggestions of a taken name', () => {
    expect(toFormOutcome(problemOf(buildLoginNameTakenProblem()))).toEqual({
      kind: 'fields',
      fields: [
        {
          field: 'loginName',
          kind: 'login-name-taken',
          message: 'Ese usuario ya existe. Probá con uno de estos:',
        },
      ],
      notice: null,
      suggestions: ['aldara02', 'aldara77', 'aldaraxx'],
    });
  });

  it.each([[[]], [undefined]])('asks for another name without suggestions (%o)', (suggestions) => {
    const body = { ...buildProblemDetail({ code: 'login-name-taken', status: 409 }), suggestions };

    expect(toFormOutcome(problemOf(body))).toMatchObject({
      fields: [{ message: 'Ese usuario ya existe. Elegí otro.' }],
      suggestions: [],
    });
  });

  it('marks the password that was leaked', () => {
    expect(toFormOutcome(of('password-compromised', 422))).toMatchObject({
      kind: 'fields',
      fields: [{ field: 'password', message: expect.stringContaining('filtraciones') as string }],
    });
  });

  it.each([
    [of('turnstile-failed', 422), { kind: 'turnstile-failed' }],
    [of('rate-limited', 429, '30'), { kind: 'rate-limited', seconds: 30 }],
    [of('rate-limited', 429), { kind: 'rate-limited', seconds: 60 }],
    [of('registration-disabled', 503), { kind: 'closed' }],
  ])('reads %o', (problem, outcome) => {
    expect(toFormOutcome(problem)).toEqual(outcome);
  });

  it.each([
    of('game-server-unavailable', 503),
    of('unavailable', 503),
    of('unexpected', 500),
    of('not-found', 404),
  ])('treats $code as unavailable, with its support code', (problem) => {
    expect(toFormOutcome(problem)).toEqual({ kind: 'unavailable', supportCode: problem.traceId });
  });

  it('treats the lack of an answer as unavailable', () => {
    expect(toFormOutcome(NETWORK)).toEqual({ kind: 'unavailable', supportCode: null });
  });
});

const MODEL: RegisterFormModel = {
  ...EMPTY_REGISTER_FORM,
  loginName: 'korven01',
  email: 'korven@example.com',
  password: 'una-clave',
  passwordRepeat: 'una-clave',
  acceptedTerms: true,
};

describe('toCreateAccountBody', () => {
  it('sends the fields of the contract, without the repeated password', () => {
    expect(toCreateAccountBody(MODEL, 'token')).toStrictEqual({
      loginName: 'korven01',
      email: 'korven@example.com',
      password: 'una-clave',
      acceptedTerms: true,
      turnstileToken: 'token',
    });
  });
});

describe('createAttemptKeys', () => {
  const keys = () => {
    let count = 0;
    return createAttemptKeys(() => `key-${String(++count)}`);
  };

  it('uses the same key again after a request without an answer', () => {
    const attempts = keys();
    const first = attempts.next(MODEL);
    attempts.settle(NETWORK);

    expect(attempts.next({ ...MODEL })).toBe(first);
  });

  it('uses a new key when something was changed since', () => {
    const attempts = keys();
    attempts.next(MODEL);
    attempts.settle(NETWORK);

    expect(attempts.next({ ...MODEL, passwordRepeat: 'otra' })).toBe('key-2');
  });

  it.each([null, of('unexpected', 500), of('turnstile-failed', 422)])(
    'uses a new key after an answer (%#)',
    (problem) => {
      const attempts = keys();
      attempts.next(MODEL);
      attempts.settle(problem);

      expect(attempts.next(MODEL)).toBe('key-2');
    },
  );
});
