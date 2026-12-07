import type {
  AccountCreated,
  LoginNameTakenProblem,
  ProblemDetail,
  ValidationProblemDetail,
} from '../../src/app/data-access/models';
import {
  buildAccountCreated,
  buildLoginNameTakenProblem,
  buildProblemDetail,
  buildValidationProblemDetail,
} from '../../src/testing/factories';

/** The token a test sends to be rejected. */
export const FAILING_TOKEN = 'XXXX.DUMMY.TOKEN.FAIL';
export const COMPROMISED_PASSWORDS: readonly string[] = ['password1', '12345678', 'qwerty123'];
export const TAKEN_LOGIN_NAMES: readonly string[] = ['admin', 'test', 'aldara01'];

/** More attempts than this in a window are limited. */
export const ATTEMPTS_PER_WINDOW = 5;
export const WINDOW_MS = 60_000;
export const RETRY_AFTER_SECONDS = 30;

/**
 * Optional: what the mock remembers is kept apart for each value of this cookie, so tests that
 * run at the same time do not limit or take names from each other.
 */
export const ACCOUNTS_SESSION_COOKIE = 'mu_accounts_session';

const SUFFIXES = ['02', '77', 'xx'];
const ROOT_ROOM = 8;
const MIN_ROOT = 2;

/** Three names that are free and valid for the contract. */
export function suggestionsFor(loginName: string, isTaken: (name: string) => boolean): string[] {
  const root = loginName.slice(0, ROOT_ROOM).padEnd(MIN_ROOT, 'x');
  const found: string[] = [];
  const offer = (name: string): void => {
    if (found.length < SUFFIXES.length && !isTaken(name) && !found.includes(name)) found.push(name);
  };
  for (const suffix of SUFFIXES) offer(root + suffix);
  for (let n = 10; found.length < SUFFIXES.length && n < 100; n++) offer(root + String(n));
  return found;
}

export function accountCreated(loginName: string, now: number): AccountCreated {
  return buildAccountCreated({ loginName, createdAt: new Date(now).toISOString() });
}

function accountProblem(code: ProblemDetail['code'], status: number, title: string): ProblemDetail {
  return buildProblemDetail({
    type: `https://mudynasty.example/problems/${code}`,
    title,
    status,
    code,
    instance: '/api/accounts',
  });
}

export const turnstileFailed = (): ProblemDetail =>
  accountProblem('turnstile-failed', 422, 'No pudimos verificar que sos una persona');
export const passwordCompromised = (): ProblemDetail =>
  accountProblem('password-compromised', 422, 'Esa contraseña apareció en filtraciones');
export const rateLimited = (): ProblemDetail =>
  accountProblem('rate-limited', 429, 'Demasiados intentos');
export const registrationDisabled = (): ProblemDetail =>
  accountProblem('registration-disabled', 503, 'El registro todavía no está abierto');
export const gameServerUnavailable = (): ProblemDetail =>
  accountProblem('game-server-unavailable', 503, 'No pudimos crear la cuenta ahora');

export function loginNameTaken(suggestions: string[]): LoginNameTakenProblem {
  return buildLoginNameTakenProblem({
    ...accountProblem('login-name-taken', 409, 'Ese usuario ya existe'),
    suggestions,
  });
}

export function invalidAccount(errors: ValidationProblemDetail['errors']): ValidationProblemDetail {
  return buildValidationProblemDetail({
    ...accountProblem('validation', 400, 'Hay datos para corregir'),
    errors,
  });
}
