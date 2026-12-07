import { defineConfig } from 'vitest/config';

/** Node side suites: the boundary rules, the mock server and the build scripts. */
export default defineConfig({
  // The build scripts import pure modules of the application, which use its path aliases.
  resolve: { tsconfigPaths: true },
  test: {
    include: ['tools/**/*.spec.ts', 'mocks/**/*.spec.ts', 'scripts/**/*.spec.ts'],
    environment: 'node',
    testTimeout: 60_000,
    hookTimeout: 60_000,
  },
});
