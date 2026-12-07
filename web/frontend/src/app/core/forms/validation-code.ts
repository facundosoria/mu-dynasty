/** Codes of the validation errors of the site: those of the contract and those of the front. */
export type ValidationCode =
  | 'required'
  | 'min-length'
  | 'max-length'
  | 'pattern'
  | 'format'
  | 'range'
  | 'must-be-true'
  | 'password-mismatch';

/** What is read of an issue of Zod. It names no Zod type, so the mock server can use it too. */
export interface SchemaIssue {
  readonly code?: string;
  readonly origin?: string;
  readonly format?: string;
}

/** The only translation of an issue of the generated schemas into a code of the site. */
export function validationCodeOf(issue: SchemaIssue, value: unknown): ValidationCode {
  if (value === undefined || value === null || value === '') return 'required';
  switch (issue.code ?? '') {
    case 'too_small':
      return issue.origin === 'string' ? 'min-length' : 'range';
    case 'too_big':
      return issue.origin === 'string' ? 'max-length' : 'range';
    case 'invalid_value':
      // The only literal the contract asks for is `true`.
      return 'must-be-true';
    case 'invalid_format':
      return issue.format === 'email' ? 'format' : 'pattern';
    default:
      return 'format';
  }
}
