import { defineScenario } from '../scenario';

/** The challenge against bots never passes: the site serves the key that always blocks. */
export const turnstileFails = defineScenario('turnstile-fails');
