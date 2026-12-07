import { problemMessage } from '@core';
import type { CreateAccountRequest } from '@data-access/models';
import type { Problem } from '@shared/util';
import { FIELD_ORDER, type RegisterField, type RegisterFormModel } from './register.form';

export interface FieldMessage {
  readonly field: RegisterField;
  /** Tells the errors apart: `login-name-taken` brings suggestions with it. */
  readonly kind: string;
  readonly message: string;
}

/** What the form does about a failed request. */
export type FormOutcome =
  | {
      readonly kind: 'fields';
      readonly fields: readonly FieldMessage[];
      /** What belongs to no field of the form, for the notice above the button. */
      readonly notice: string | null;
      readonly suggestions: readonly string[];
    }
  | { readonly kind: 'turnstile-failed' }
  | { readonly kind: 'rate-limited'; readonly seconds: number }
  | { readonly kind: 'closed' }
  | { readonly kind: 'unavailable'; readonly supportCode: string | null };

/** When the server limits the requests without saying for how long. */
const DEFAULT_WAIT_SECONDS = 60;

function isFormField(name: string): name is RegisterField {
  return FIELD_ORDER.some((field) => field === name);
}

function fieldOutcome(
  fields: readonly FieldMessage[],
  notice: string | null = null,
  suggestions: readonly string[] = [],
): FormOutcome {
  return { kind: 'fields', fields, notice, suggestions };
}

function invalidFields(problem: Problem): FormOutcome {
  const fields: FieldMessage[] = [];
  const others: string[] = [];
  for (const { field, message } of problem.fieldErrors) {
    if (isFormField(field)) fields.push({ field, kind: 'server', message });
    else others.push(message);
  }
  if (fields.length === 0 && others.length === 0) others.push(problemMessage(problem).action);
  return fieldOutcome(fields, others.length > 0 ? others.join(' ') : null);
}

function suggestionsOf(problem: Problem): readonly string[] {
  const suggestions = problem.extensions['suggestions'];
  return Array.isArray(suggestions)
    ? suggestions.filter((name): name is string => typeof name === 'string')
    : [];
}

function takenName(problem: Problem): FormOutcome {
  const suggestions = suggestionsOf(problem);
  const message =
    suggestions.length > 0
      ? $localize`Ese usuario ya existe. Probá con uno de estos:`
      : $localize`Ese usuario ya existe. Elegí otro.`;
  return fieldOutcome(
    [{ field: 'loginName', kind: 'login-name-taken', message }],
    null,
    suggestions,
  );
}

export function toFormOutcome(problem: Problem): FormOutcome {
  switch (problem.code) {
    case 'validation':
      return invalidFields(problem);
    case 'login-name-taken':
      return takenName(problem);
    case 'password-compromised':
      return fieldOutcome([
        {
          field: 'password',
          kind: 'password-compromised',
          message: $localize`Esa contraseña apareció en filtraciones de otros sitios. Elegí otra.`,
        },
      ]);
    case 'turnstile-failed':
      return { kind: 'turnstile-failed' };
    case 'rate-limited':
      return { kind: 'rate-limited', seconds: problem.retryAfterSeconds ?? DEFAULT_WAIT_SECONDS };
    case 'registration-disabled':
      return { kind: 'closed' };
    default:
      return { kind: 'unavailable', supportCode: problem.traceId };
  }
}

/** The body of the request: the repetition of the password never leaves the browser. */
export function toCreateAccountBody(
  model: RegisterFormModel,
  turnstileToken: string,
): CreateAccountRequest {
  return {
    loginName: model.loginName,
    email: model.email,
    password: model.password,
    acceptedTerms: model.acceptedTerms as true,
    turnstileToken,
  };
}

function sameFields(one: RegisterFormModel, other: RegisterFormModel): boolean {
  return FIELD_ORDER.every((field) => one[field] === other[field]);
}

export interface AttemptKeys {
  /** The `Idempotency-Key` of the attempt that is about to be sent. */
  next(model: RegisterFormModel): string;
  /** How the attempt ended; `null` when the account was created. */
  settle(problem: Problem | null): void;
}

/**
 * A new key for each attempt. The same one is used again only when the request got no answer,
 * so the server may already have done it, and nothing was changed since.
 */
export function createAttemptKeys(uuid: () => string): AttemptKeys {
  let attempt: { readonly key: string; readonly model: RegisterFormModel } | null = null;
  return {
    next(model) {
      if (!attempt || !sameFields(attempt.model, model)) {
        attempt = { key: uuid(), model: { ...model } };
      }
      return attempt.key;
    },
    settle(problem) {
      if (problem?.kind !== 'network') attempt = null;
    },
  };
}
