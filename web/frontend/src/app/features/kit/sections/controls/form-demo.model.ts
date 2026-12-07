import type { StrengthScore } from '@shared/ui';

export interface DemoAccount {
  name: string;
  password: string;
  world: string;
  terms: boolean;
}

export const EMPTY_ACCOUNT: DemoAccount = { name: '', password: '', world: '', terms: false };

/** The name the simulated server rejects. */
export const TAKEN_NAME = 'ocupado';

/** A toy measure to fill the meter; the real one belongs to the registration. */
export function demoScore(password: string): StrengthScore {
  const checks = [/.{8,}/, /[A-Z]/, /\d/, /[^A-Za-z0-9]/];
  return checks.filter((check) => check.test(password)).length as StrengthScore;
}
