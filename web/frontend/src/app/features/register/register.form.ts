import {
  MAX_LENGTH,
  type SchemaFn,
  type ValidationError,
  metadata,
  readonly,
  validate,
  validateStandardSchema,
} from '@angular/forms/signals';
import { type ValidationParams, validationCodeOf, validationMessage } from '@core';
import {
  CreateAccountBody,
  createAccountBodyEmailMax,
  createAccountBodyLoginNameMax,
  createAccountBodyLoginNameMin,
  createAccountBodyPasswordMax,
  createAccountBodyPasswordMin,
} from '@data-access/accounts';

export interface RegisterFormModel {
  loginName: string;
  email: string;
  password: string;
  passwordRepeat: string;
  acceptedTerms: boolean;
}

export type RegisterField = keyof RegisterFormModel;

export const EMPTY_REGISTER_FORM: RegisterFormModel = {
  loginName: '',
  email: '',
  password: '',
  passwordRepeat: '',
  acceptedTerms: false,
};

/** The order of the fields on the screen, which is the order the focus looks for errors. */
export const FIELD_ORDER: readonly RegisterField[] = [
  'loginName',
  'email',
  'password',
  'passwordRepeat',
  'acceptedTerms',
];

/** The limits of the contract, read from the generated schema. */
export const LIMITS: Readonly<Record<RegisterField, ValidationParams>> = {
  loginName: { min: createAccountBodyLoginNameMin, max: createAccountBodyLoginNameMax },
  email: { max: createAccountBodyEmailMax },
  password: { min: createAccountBodyPasswordMin, max: createAccountBodyPasswordMax },
  passwordRepeat: {},
  acceptedTerms: {},
};

/** The rules of the contract for what the player types; the token of Turnstile is not typed. */
const FIELDS_OF_CONTRACT = CreateAccountBody.omit({ turnstileToken: true });

export const PASSWORD_MISMATCH = 'password-mismatch';

/** While `isSending` the fields can be read and focused, not changed. */
export function registerSchema(isSending: () => boolean): SchemaFn<RegisterFormModel> {
  return (path) => {
    validateStandardSchema(path, () => FIELDS_OF_CONTRACT);
    validate(path.passwordRepeat, ({ value, valueOf }) =>
      value() === valueOf(path.password) ? undefined : { kind: PASSWORD_MISMATCH },
    );
    // Only the attribute of the control: the length itself is already a rule of the schema.
    metadata(path.loginName, MAX_LENGTH, () => LIMITS.loginName.max);
    readonly(path.loginName, { when: isSending });
    readonly(path.email, { when: isSending });
    readonly(path.password, { when: isSending });
    readonly(path.passwordRepeat, { when: isSending });
    readonly(path.acceptedTerms, { when: isSending });
  };
}

/** The text under a field for its first error. An error of the server brings its own. */
export function fieldMessage(field: RegisterField, error: ValidationError, value: unknown): string {
  if (error.kind === 'standardSchema' && 'issue' in error) {
    const code = validationCodeOf(error.issue as object, value);
    return validationMessage(code, field, LIMITS[field]);
  }
  if (error.kind === PASSWORD_MISMATCH) return validationMessage(PASSWORD_MISMATCH, field);
  return error.message ?? validationMessage('format', field, LIMITS[field]);
}
