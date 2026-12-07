/** How an item is being looked at: its level and its options. */
export interface SimulationConfig {
  readonly level: number;
  readonly excellent: boolean;
  readonly ancient: boolean;
  readonly option: number;
}

export const MAX_LEVEL = 15;
export const MAX_OPTION = 4;

/** The configuration every difference is measured against: +0 without options. */
export const BASE_CONFIG: SimulationConfig = {
  level: 0,
  excellent: false,
  ancient: false,
  option: 0,
};

/** The levels from +0 to +15. */
export const LEVELS: readonly number[] = Array.from({ length: MAX_LEVEL + 1 }, (_, level) => level);

/** An integer from 0 to `maximum`; what is not a number is 0. */
function clamp(value: number, maximum: number): number {
  return Number.isNaN(value) ? 0 : Math.max(0, Math.min(maximum, Math.trunc(value)));
}

export function clampLevel(level: number): number {
  return clamp(level, MAX_LEVEL);
}

/** A valid configuration out of partial or untrusted values. An ancient item is excellent. */
export function normalizeConfig(config: Partial<SimulationConfig>): SimulationConfig {
  const { level, excellent, ancient, option } = { ...BASE_CONFIG, ...config };
  return {
    level: clampLevel(level),
    excellent: excellent || ancient,
    ancient,
    option: clamp(option, MAX_OPTION),
  };
}
