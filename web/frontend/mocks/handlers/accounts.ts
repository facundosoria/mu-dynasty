import { http, type RequestHandler } from 'msw';
import { validationCodeOf } from '../../src/app/core/forms/validation-code';
import {
  CreateAccountBody,
  CreateAccountHeader,
} from '../../src/app/data-access/generated/schemas/accounts/accounts.zod';
import type { FieldError } from '../../src/app/data-access/models';
import {
  ACCOUNTS_SESSION_COOKIE,
  ATTEMPTS_PER_WINDOW,
  COMPROMISED_PASSWORDS,
  FAILING_TOKEN,
  RETRY_AFTER_SECONDS,
  TAKEN_LOGIN_NAMES,
  WINDOW_MS,
  accountCreated,
  invalidAccount,
  loginNameTaken,
  passwordCompromised,
  rateLimited,
  registrationDisabled,
  suggestionsFor,
  turnstileFailed,
} from '../fixtures/accounts';
import { readCookie, scenarioFromRequest, type ScenarioName } from '../scenario';
import { problemResponse } from './problem';

interface Session {
  /** What was answered to each key, with the request it answered. */
  readonly answers: Map<string, { readonly request: string; readonly response: Response }>;
  readonly createdNames: Set<string>;
  attempts: number[];
  blockedUntil: number;
}

function newSession(): Session {
  return { answers: new Map(), createdNames: new Set(), attempts: [], blockedUntil: 0 };
}

type Body = Record<string, unknown>;

async function readBody(request: Request): Promise<Body> {
  try {
    const body: unknown = await request.json();
    return typeof body === 'object' && body !== null ? (body as Body) : {};
  } catch {
    return {};
  }
}

/** A retry carries a new token of Turnstile, which works once: it is left out. */
function fingerprint(body: Body): string {
  return JSON.stringify({ ...body, turnstileToken: undefined });
}

function fieldErrors(body: Body): FieldError[] {
  const result = CreateAccountBody.strict().safeParse(body);
  if (result.success) return [];
  return result.error.issues.map((issue) => {
    const field = String(issue.path[0] ?? ('keys' in issue ? issue.keys[0] : 'body'));
    const code = validationCodeOf(issue, body[field]);
    return {
      field,
      // The contract has no code for the repetition, which never gets here.
      code: code === 'password-mismatch' ? 'format' : code,
      message: `Revisá el campo ${field}.`,
    };
  });
}

function keyErrors(key: string | null): FieldError[] {
  if (CreateAccountHeader.safeParse({ 'Idempotency-Key': key }).success) return [];
  const code = key === null ? 'required' : 'format';
  return [{ field: 'Idempotency-Key', code, message: 'Falta la clave del intento.' }];
}

/** Counts the attempt; true when there have been too many. */
function limited(session: Session, now: number): boolean {
  if (now < session.blockedUntil) return true;
  session.attempts = session.attempts.filter((at) => now - at < WINDOW_MS);
  if (session.attempts.length < ATTEMPTS_PER_WINDOW) {
    session.attempts.push(now);
    return false;
  }
  // Waiting what the answer asks for is enough to try again.
  session.attempts = [];
  session.blockedUntil = now + RETRY_AFTER_SECONDS * 1000;
  return true;
}

function limitedResponse(): Response {
  const response = problemResponse(rateLimited());
  response.headers.set('Retry-After', String(RETRY_AFTER_SECONDS));
  return response;
}

function isTaken(session: Session, name: string): boolean {
  const lower = name.toLowerCase();
  return TAKEN_LOGIN_NAMES.includes(lower) || session.createdNames.has(lower);
}

/** Steps 4 to 8 of a creation, in the order the back end follows. */
function decide(session: Session, body: Body, scenario: ScenarioName, now: number): Response {
  const errors = fieldErrors(body);
  if (errors.length > 0) return problemResponse(invalidAccount(errors));
  const { loginName, password, turnstileToken } = body as Record<string, string>;
  if (scenario === 'turnstile-fails' || turnstileToken === FAILING_TOKEN) {
    return problemResponse(turnstileFailed());
  }
  if (COMPROMISED_PASSWORDS.includes(password ?? '')) return problemResponse(passwordCompromised());
  const name = loginName ?? '';
  if (isTaken(session, name)) {
    const suggestions = suggestionsFor(name, (candidate) => isTaken(session, candidate));
    return problemResponse(loginNameTaken(suggestions));
  }
  session.createdNames.add(name.toLowerCase());
  return Response.json(accountCreated(name, now), { status: 201 });
}

async function createAccount(
  sessions: Map<string, Session>,
  request: Request,
  now: number,
): Promise<Response> {
  const scenario = scenarioFromRequest(request);
  if (scenario === 'registration-closed') return problemResponse(registrationDisabled());

  const key = request.headers.get('idempotency-key');
  const missing = keyErrors(key);
  if (key === null || missing.length > 0) return problemResponse(invalidAccount(missing));

  const cookie = readCookie(request.headers.get('cookie'), ACCOUNTS_SESSION_COOKIE) ?? '';
  const sessionKey = `${scenario}:${cookie}`;
  const session = sessions.get(sessionKey) ?? newSession();
  sessions.set(sessionKey, session);

  const body = await readBody(request);
  const sent = fingerprint(body);
  const earlier = session.answers.get(key);
  if (earlier?.request === sent) return earlier.response.clone();

  if (limited(session, now)) return limitedResponse();

  const response = decide(session, body, scenario, now);
  session.answers.set(key, { request: sent, response: response.clone() });
  return response;
}

/** `POST /api/accounts` with memory, per scenario; every call starts with an empty one. */
export function createAccountHandlers(now: () => number = Date.now): RequestHandler[] {
  const sessions = new Map<string, Session>();
  return [http.post('*/api/accounts', ({ request }) => createAccount(sessions, request, now()))];
}
