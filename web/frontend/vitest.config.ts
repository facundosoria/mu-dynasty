import { defineConfig } from 'vitest/config';

// Merged by the Angular unit-test builder, which cannot express per folder thresholds.
export default defineConfig({
  test: {
    coverage: {
      thresholds: {
        lines: 80,
        branches: 80,
        '**/shared/util/**': { lines: 90, branches: 90 },
        '**/features/wiki/domain/**': { lines: 90, branches: 90 },
      },
    },
  },
});
