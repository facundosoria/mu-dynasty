import { toCountdownParts } from '@shared/util';

const HOURS_PER_DAY = 24;

/** How long until a start: «Ahora», «en 45 s», «en 12 min» or «en 3 h 05 min». */
export function describeTimeUntil(startsAtMs: number, nowMs: number): string {
  const { days, hours, minutes, seconds } = toCountdownParts(startsAtMs - nowMs);
  const allHours = days * HOURS_PER_DAY + hours;
  if (allHours > 0) {
    const paddedMinutes = String(minutes).padStart(2, '0');
    return $localize`en ${allHours}:hours: h ${paddedMinutes}:minutes: min`;
  }
  if (minutes > 0) return $localize`en ${minutes}:minutes: min`;
  if (seconds > 0) return $localize`en ${seconds}:seconds: s`;
  return $localize`Ahora`;
}
