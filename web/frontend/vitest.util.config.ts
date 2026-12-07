import { defineConfig, mergeConfig } from 'vitest/config';
import unitTestConfig from './vitest.config';

/**
 * `shared/util` on its own, without an Angular build: its functions are pure, and the mutation
 * run starts the tests once for every mutant.
 */
export default mergeConfig(
  unitTestConfig,
  defineConfig({
    // The specs use the globals the Angular builder gives them.
    test: { include: ['src/app/shared/util/**/*.spec.ts'], globals: true },
  }),
);
