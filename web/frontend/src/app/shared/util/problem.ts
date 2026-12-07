export type ProblemKind =
  | 'network'
  | 'not-found'
  | 'validation'
  | 'conflict'
  | 'rate-limited'
  | 'unavailable'
  | 'unexpected';

export interface FieldProblem {
  readonly field: string;
  readonly code: string;
  readonly message: string;
}

/** The only shape of an error the screens see (02-frontend.md §5.1). */
export interface Problem {
  readonly kind: ProblemKind;
  /** HTTP status, or 0 when there was no response. */
  readonly status: number;
  /** Stable code of the contract, for example `login-name-taken`. */
  readonly code: string;
  readonly title: string;
  readonly detail: string | null;
  readonly traceId: string | null;
  readonly fieldErrors: readonly FieldProblem[];
  readonly retryAfterSeconds: number | null;
  readonly extensions: Readonly<Record<string, unknown>>;
}
