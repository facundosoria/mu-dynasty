import { fileURLToPath } from 'node:url';
import { defineConfig, mergeConfig } from 'vitest/config';
import unitTestConfig from './vitest.config';

const app = fileURLToPath(new URL('./src/app', import.meta.url));

/**
 * The wiki domain on its own, without an Angular build (`npm run test:domain`). It keeps the
 * thresholds of the unit tests and adds what the builder would otherwise do.
 */
export default mergeConfig(
  unitTestConfig,
  defineConfig({
    resolve: {
      alias: [
        { find: /^@core$/, replacement: `${app}/core/index.ts` },
        { find: /^@(shared|data-access)\/(\w+)$/, replacement: `${app}/$1/$2/index.ts` },
      ],
    },
    test: {
      include: ['src/app/features/wiki/domain/**/*.spec.ts'],
      // The domain reaches Angular through the barrel of data-access, and without a build
      // the Angular libraries have to compile themselves on load.
      setupFiles: ['@angular/compiler'],
      coverage: {
        include: ['src/app/features/wiki/domain/**/*.ts'],
        exclude: ['**/index.ts', '**/*.testing.ts', '**/__legacy__/**'],
      },
    },
  }),
);
