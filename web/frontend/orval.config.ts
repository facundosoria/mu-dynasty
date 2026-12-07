import { defineConfig } from 'orval';

const input = { target: '../api/openapi.yaml' };

export default defineConfig({
  api: {
    input,
    output: {
      client: 'angular',
      mode: 'tags-split',
      namingConvention: 'kebab-case',
      target: 'src/app/data-access/generated',
      schemas: 'src/app/data-access/generated/models',
      baseUrl: '/api',
      clean: true,
      formatter: 'prettier',
      override: { angular: { retrievalClient: 'httpResource', provideIn: 'root' } },
    },
  },
  schemas: {
    input,
    output: {
      client: 'zod',
      mode: 'tags-split',
      namingConvention: 'kebab-case',
      target: 'src/app/data-access/generated/schemas',
      fileExtension: '.zod.ts',
      override: { zod: { generateEachHttpStatus: true } },
      formatter: 'prettier',
    },
  },
  mocks: {
    input,
    output: {
      client: 'fetch',
      mode: 'tags-split',
      namingConvention: 'kebab-case',
      target: 'mocks/generated',
      schemas: 'mocks/generated/models',
      baseUrl: '/api',
      clean: true,
      formatter: 'prettier',
      mock: { generators: [{ type: 'msw', useExamples: true, delay: false }] },
    },
  },
});
