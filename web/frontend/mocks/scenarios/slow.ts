import { defineScenario } from '../scenario';

/** Every answer takes 2500 ms (see handlers/with-latency.ts). */
export const slow = defineScenario('slow');
