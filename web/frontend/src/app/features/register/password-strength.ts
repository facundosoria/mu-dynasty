import type { StrengthScore } from '@shared/ui/strength-meter/strength-meter';

export interface PasswordStrength {
  readonly score: StrengthScore;
  readonly label: string;
}

const LONG = 10;
const VERY_LONG = 14;
const VARIED_CLASSES = 3;
/** Shorter context texts would match almost anything. */
const MIN_CONTEXT = 3;
const SITE_NAME = 'mudynasty';

const CHARACTER_CLASSES = [/[a-z]/, /[A-Z]/, /\d/, /[^A-Za-z\d]/];
const REPEATED = /(.)\1\1/;
const RUN_LENGTH = 4;
/** Rows whose neighbours make a guessable run, read in both directions. */
const ROWS = ['abcdefghijklmnopqrstuvwxyz', '01234567890', 'qwertyuiop', 'asdfghjkl', 'zxcvbnm'];
const RUNS: readonly string[] = ROWS.flatMap((row) => [row, Array.from(row).reverse().join('')]);

function hasRun(password: string): boolean {
  return Array.from({ length: password.length - RUN_LENGTH + 1 }, (_, start) =>
    password.slice(start, start + RUN_LENGTH),
  ).some((piece) => RUNS.some((run) => run.includes(piece)));
}

function labelOf(score: StrengthScore): string {
  const labels: Record<StrengthScore, string> = {
    0: $localize`Muy débil`,
    1: $localize`Débil`,
    2: $localize`Aceptable`,
    3: $localize`Buena`,
    4: $localize`Muy buena`,
  };
  return labels[score];
}

function scoreOf(password: string, context: readonly string[]): StrengthScore {
  const lower = password.toLowerCase();
  const guessable = [...context, SITE_NAME].some(
    (text) => text.length >= MIN_CONTEXT && lower.includes(text.toLowerCase()),
  );
  if (password === '' || guessable) return 0;
  const points = [
    password.length >= LONG,
    password.length >= VERY_LONG,
    CHARACTER_CLASSES.filter((kind) => kind.test(password)).length >= VARIED_CLASSES,
    !REPEATED.test(password) && !hasRun(lower),
  ];
  return points.filter(Boolean).length as StrengthScore;
}

/** A hint for whoever is typing. It never blocks the form: the server has the last word. */
export function passwordStrength(password: string, context: readonly string[]): PasswordStrength {
  const score = scoreOf(password, context);
  return { score, label: labelOf(score) };
}
