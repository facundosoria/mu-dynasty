import type { GameEvent } from '@data-access/models';

const MINUTE_MS = 60_000;

/** `over`: the announced start, and the time it lasts, are already past. */
export type EventStatus = 'unscheduled' | 'upcoming' | 'running' | 'over';

export function eventStatus(
  { nextStartsAt, durationMinutes }: Pick<GameEvent, 'nextStartsAt' | 'durationMinutes'>,
  nowMs: number,
): EventStatus {
  if (nextStartsAt === null) return 'unscheduled';
  const start = Date.parse(nextStartsAt);
  if (nowMs < start) return 'upcoming';
  return nowMs < start + (durationMinutes ?? 0) * MINUTE_MS ? 'running' : 'over';
}
