import { MAX_OPTION, type SimulationConfig } from './simulation';

/** Turning excellent off turns ancient off too. */
export function toggleExcellent(config: SimulationConfig): SimulationConfig {
  const excellent = !config.excellent;
  return { ...config, excellent, ancient: excellent && config.ancient };
}

/** Turning ancient on turns excellent on too. */
export function toggleAncient(config: SimulationConfig): SimulationConfig {
  const ancient = !config.ancient;
  return { ...config, ancient, excellent: ancient || config.excellent };
}

/** The item option goes from 0 to 4 and starts again. */
export function nextOption(config: SimulationConfig): SimulationConfig {
  return { ...config, option: (config.option + 1) % (MAX_OPTION + 1) };
}
