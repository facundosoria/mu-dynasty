// @ts-check
import eslint from '@eslint/js';
import angular from 'angular-eslint';
import boundaries from 'eslint-plugin-boundaries';
import { defineConfig, globalIgnores } from 'eslint/config';
import tseslint from 'typescript-eslint';

const LAYERS = [
  { type: 'core', pattern: 'src/app/core' },
  { type: 'shared-util', pattern: 'src/app/shared/util' },
  { type: 'shared-motion', pattern: 'src/app/shared/motion' },
  { type: 'shared-ui', pattern: 'src/app/shared/ui' },
  { type: 'data-access', pattern: 'src/app/data-access' },
  { type: 'widgets', pattern: 'src/app/widgets' },
  { type: 'layout', pattern: 'src/app/layout' },
  { type: 'feature', pattern: 'src/app/features/*', capture: ['feature'] },
  { type: 'dev', pattern: 'src/app/dev' },
];

/** How each layer may be entered from outside: only through its public files. */
const ENTRY_POINTS = {
  core: 'index.ts',
  'shared-util': 'index.ts',
  'shared-motion': 'index.ts',
  'shared-ui': 'index.ts',
  layout: 'index.ts',
  'data-access': ['models.ts', '*/index.ts'],
  // `initial.ts` is the part of a widget that the frame of the site needs at once.
  widgets: ['*/index.ts', '*/initial.ts'],
  feature: ['*.routes.ts', 'index.ts'],
  dev: 'index.ts',
};

const APP = 'app';
const SHARED = ['shared-ui', 'shared-motion', 'shared-util'];

/** What each layer may depend on (02-frontend.md §1.1). */
const ALLOWED = {
  'shared-util': [],
  'shared-motion': ['shared-util'],
  'shared-ui': ['shared-util', 'shared-motion'],
  core: ['shared-util', 'shared-motion'],
  'data-access': ['core', 'shared-util'],
  widgets: [...SHARED, 'core', 'data-access'],
  layout: [...SHARED, 'core', 'data-access', 'widgets'],
  feature: [...SHARED, 'core', 'data-access', 'widgets'],
  dev: [...SHARED, 'core', 'data-access'],
  [APP]: [APP, ...SHARED, 'core', 'data-access', 'layout', 'feature', 'dev'],
};

/**
 * What reaches the initial bundle imports the files of `shared/ui` themselves: one import of
 * its barrel there keeps in that bundle every component any lazy screen uses.
 */
const INITIAL_LAYERS = [APP, 'layout', 'widgets'];
/** The screens a visitor lands on, which download only what they draw. */
const DIRECT_UI_FEATURES = ['home', 'register'];
const INITIAL_FILES = [
  'src/app/*.ts',
  'src/app/layout/**/*.ts',
  'src/app/widgets/community/**/*.ts',
  'src/app/widgets/launch/**/*.ts',
  'src/app/widgets/server/**/*.ts',
];
const NO_UI_BARREL = {
  name: '@shared/ui',
  message: 'Esto va en el bundle inicial: importá @shared/ui/<componente>, no el barril.',
};

const NO_FEATURE_BARREL = {
  name: '@shared/ui',
  message: 'Acá va @shared/ui/<componente>, no el barril.',
};
/** Imported where visitors land, it would come down with the page, with the CDK behind it. */
const NO_STATIC_ANNOUNCER = {
  name: '@angular/cdk/a11y',
  importNames: ['LiveAnnouncer'],
  message:
    'Se pide recién cuando hay algo que decir: injectAnnouncement() de @shared/ui/toast/announcer.',
};

/**
 * @param {string} from
 * @param {string} target
 */
function entryOf(from, target) {
  // Widgets are presentation: from the data layer they only see the models.
  let fileInternalPath =
    from === 'widgets' && target === 'data-access' ? 'models.ts' : ENTRY_POINTS[target];
  if (target === 'shared-ui' && INITIAL_LAYERS.includes(from)) {
    fileInternalPath = [fileInternalPath, '*/index.ts', '*/*.ts'];
  }
  return { element: { type: target, fileInternalPath } };
}

/**
 * The application layer is made of files, not of a folder.
 *
 * @param {string} layer
 */
function selectorOf(layer) {
  return layer === APP ? { file: { categories: APP } } : { element: { type: layer } };
}

const POLICIES = Object.entries(ALLOWED)
  .filter(([, targets]) => targets.length > 0)
  .map(([from, targets]) => ({
    from: selectorOf(from),
    allow: targets.map((target) => ({
      to: target === APP ? selectorOf(APP) : entryOf(from, target),
    })),
  }));

const GENERATED_IMPORT = {
  group: ['**/data-access/generated', '**/data-access/generated/**'],
  message: 'Importá desde data-access/<dominio> o data-access/models.',
};

const NO_HTTP_IMPORT = {
  name: '@angular/common/http',
  message: 'shared y widgets no hacen HTTP: reciben datos por input().',
};

/** ARIA attributes that hold ids, tokens or numbers: there is nothing to translate. */
const NON_TEXT_ARIA_ATTRIBUTES = [
  'aria-activedescendant',
  'aria-atomic',
  'aria-busy',
  'aria-checked',
  'aria-controls',
  'aria-current',
  'aria-describedby',
  'aria-details',
  'aria-disabled',
  'aria-errormessage',
  'aria-expanded',
  'aria-haspopup',
  'aria-hidden',
  'aria-invalid',
  'aria-labelledby',
  'aria-level',
  'aria-live',
  'aria-modal',
  'aria-multiselectable',
  'aria-orientation',
  'aria-owns',
  'aria-posinset',
  'aria-pressed',
  'aria-readonly',
  'aria-relevant',
  'aria-required',
  'aria-selected',
  'aria-setsize',
  'aria-sort',
  'aria-valuemax',
  'aria-valuemin',
  'aria-valuenow',
];

/** Inputs of `shared/ui` that take one of a few words, and drawing attributes of SVG. */
const NON_TEXT_ATTRIBUTES = [
  'icon',
  'level',
  'padding',
  'shape',
  'size',
  'tone',
  'variant',
  'd',
  'maskUnits',
  'stop-color',
  'stroke-linecap',
  'stroke-linejoin',
  'timeZone',
  // Of tables, images, animations, state and shapes: none of them is text anybody reads.
  'scope',
  'density',
  'skeleton',
  'decoding',
  'preserveAspectRatio',
  'animate.enter',
  'data-tone',
  'ariaCurrentWhenActive',
];

const NO_INNER_HTML = {
  selector: "MemberExpression[property.name='innerHTML']",
  message: 'Usá mu-rich-text.',
};

export default defineConfig(
  globalIgnores([
    '.angular/',
    'dist/',
    'coverage/',
    'reports/',
    'playwright-report/',
    'test-results/',
    '.stryker-tmp/',
    '.lighthouseci/',
    'src/app/data-access/generated/',
    'mocks/generated/',
    '**/*.generated.ts',
    'tools/boundaries-fixtures/',
    // A verbatim copy of the old wiki, the oracle of the equivalence tests.
    'src/app/features/wiki/domain/__legacy__/',
  ]),
  {
    files: ['src/app/**/*.ts'],
    plugins: { boundaries },
    settings: {
      // The files at the root of src/app form the application layer.
      'boundaries/files': [{ pattern: 'src/app/*.ts', category: APP }],
      'boundaries/root-path': import.meta.dirname,
      'boundaries/include': ['src/app/**/*'],
      'boundaries/elements': LAYERS,
      'import/resolver': { typescript: { alwaysTryTypes: true } },
    },
    rules: {
      'boundaries/no-unknown-dependencies': 'error',
      'boundaries/no-unknown-files': 'error',
      'boundaries/dependencies': [
        'error',
        {
          default: 'disallow',
          policies: [
            ...POLICIES,
            // These import each component they use: through the barrel they also downloaded
            // what the other pages use, the dialog of the CDK included.
            ...DIRECT_UI_FEATURES.map((feature) => ({
              from: { element: { type: 'feature', captured: { feature } } },
              allow: {
                to: { element: { type: 'shared-ui', fileInternalPath: ['*/index.ts', '*/*.ts'] } },
              },
            })),
            {
              // A feature sees itself, never another feature.
              from: { element: { type: 'feature' } },
              allow: {
                to: {
                  element: {
                    type: 'feature',
                    captured: { feature: '{{ from.element.captured.feature }}' },
                  },
                },
              },
            },
          ],
        },
      ],
    },
  },
  {
    // Nobody outside data-access touches the generated client.
    files: ['src/app/**/*.ts'],
    ignores: ['src/app/data-access/**'],
    rules: { 'no-restricted-imports': ['error', { patterns: [GENERATED_IMPORT] }] },
  },
  {
    // shared and widgets do no HTTP. It repeats the generated pattern because a later rule
    // entry replaces the options of an earlier one instead of merging them.
    files: ['src/app/shared/**/*.ts', 'src/app/widgets/**/*.ts'],
    rules: {
      'no-restricted-imports': ['error', { paths: [NO_HTTP_IMPORT], patterns: [GENERATED_IMPORT] }],
    },
  },
  {
    // A later entry replaces the options of a rule, so the other restrictions are repeated.
    files: INITIAL_FILES,
    ignores: ['**/*.spec.ts'],
    rules: {
      'no-restricted-imports': ['error', { paths: [NO_UI_BARREL], patterns: [GENERATED_IMPORT] }],
    },
  },
  {
    files: ['src/app/widgets/community/**/*.ts', 'src/app/widgets/launch/**/*.ts'],
    ignores: ['**/*.spec.ts'],
    rules: {
      'no-restricted-imports': [
        'error',
        { paths: [NO_UI_BARREL, NO_HTTP_IMPORT], patterns: [GENERATED_IMPORT] },
      ],
    },
  },
  {
    files: DIRECT_UI_FEATURES.map((feature) => `src/app/features/${feature}/**/*.ts`),
    ignores: ['**/*.spec.ts'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          paths: [NO_FEATURE_BARREL],
          patterns: [GENERATED_IMPORT],
        },
      ],
    },
  },
  {
    files: ['src/app/features/home/**/*.ts'],
    ignores: ['**/*.spec.ts'],
    rules: {
      'no-restricted-imports': [
        'error',
        { paths: [NO_FEATURE_BARREL, NO_STATIC_ANNOUNCER], patterns: [GENERATED_IMPORT] },
      ],
    },
  },
  {
    files: ['src/app/**/*.ts'],
    extends: [
      eslint.configs.recommended,
      ...tseslint.configs.strictTypeChecked,
      ...tseslint.configs.stylisticTypeChecked,
      ...angular.configs.tsRecommended,
    ],
    languageOptions: { parserOptions: { projectService: true } },
    processor: angular.processInlineTemplates,
    rules: {
      '@typescript-eslint/no-explicit-any': 'error',
      // Angular components are classes whose whole behaviour lives in their decorator.
      '@typescript-eslint/no-extraneous-class': ['error', { allowWithDecorator: true }],
      '@typescript-eslint/explicit-member-accessibility': ['error', { accessibility: 'no-public' }],
      '@typescript-eslint/consistent-type-imports': 'error',
      '@typescript-eslint/switch-exhaustiveness-check': 'error',
      '@angular-eslint/prefer-on-push-component-change-detection': 'error',
      '@angular-eslint/prefer-signals': 'error',
      '@angular-eslint/prefer-inject': 'error',
      '@angular-eslint/no-empty-lifecycle-method': 'error',
      '@angular-eslint/component-selector': [
        'error',
        [
          { type: 'element', prefix: 'mu', style: 'kebab-case' },
          // Components over a native element: `button[mu-button]`, `a[mu-link]`.
          { type: 'attribute', prefix: 'mu', style: 'kebab-case' },
        ],
      ],
      '@angular-eslint/directive-selector': [
        'error',
        { type: 'attribute', prefix: 'mu', style: 'camelCase' },
      ],
      'no-restricted-globals': [
        'error',
        'window',
        'document',
        'localStorage',
        'sessionStorage',
        'navigator',
      ],
      'no-restricted-syntax': [
        'error',
        {
          selector: "CallExpression[callee.name='setInterval']",
          message: 'Usá el Clock de core/platform.',
        },
        NO_INNER_HTML,
      ],
    },
  },
  {
    // The domain of the wiki is pure TypeScript. The DOM globals are restricted above.
    files: ['src/app/features/wiki/domain/**/*.ts'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            GENERATED_IMPORT,
            {
              group: ['@angular/*', '@ngrx/*', 'rxjs', 'rxjs/*', '@core'],
              message: 'El dominio de la wiki es TypeScript puro.',
            },
          ],
        },
      ],
    },
  },
  {
    files: ['src/app/**/*.html'],
    extends: [...angular.configs.templateRecommended, ...angular.configs.templateAccessibility],
    rules: {
      '@angular-eslint/template/prefer-control-flow': 'error',
      '@angular-eslint/template/prefer-self-closing-tags': 'error',
      '@angular-eslint/template/no-inline-styles': 'error',
      // The CSP uses style-src-attr 'none', so styles are not bound either.
      'no-restricted-syntax': [
        'error',
        {
          selector: 'BoundAttribute[name=/^(style|ngStyle)/]',
          message: 'Sin [style.x] ni [ngStyle]: usá clases, data-* o CSS.',
        },
        {
          // Only mu-rich-text binds HTML, and says so next to the binding.
          selector: 'BoundAttribute[name="innerHTML"]',
          message: 'Usá mu-rich-text.',
        },
      ],
      '@angular-eslint/template/i18n': [
        'error',
        {
          checkId: false,
          checkText: true,
          checkAttributes: true,
          // Added to the defaults of the rule.
          ignoreAttributes: [
            'class',
            'routerLink',
            'href',
            'src',
            ...NON_TEXT_ARIA_ATTRIBUTES,
            ...NON_TEXT_ATTRIBUTES,
          ],
        },
      ],
    },
  },
  {
    // The Clock holds the one timer of the application, which the rule sends everybody else
    // to. A later entry replaces the options of a rule, so the other restriction is repeated.
    files: ['src/app/core/platform/clock.ts'],
    rules: { 'no-restricted-syntax': ['error', NO_INNER_HTML] },
  },
  {
    // Node side code: mocks, build scripts, end to end tests and tooling.
    files: [
      'src/*.ts',
      'src/server/**/*.ts',
      'mocks/**/*.ts',
      'scripts/**/*.ts',
      'e2e/**/*.ts',
      'tools/**/*.ts',
      '*.config.ts',
    ],
    extends: [
      eslint.configs.recommended,
      ...tseslint.configs.strictTypeChecked,
      ...tseslint.configs.stylisticTypeChecked,
    ],
    languageOptions: { parserOptions: { projectService: true } },
    rules: {
      '@typescript-eslint/consistent-type-imports': 'error',
      '@typescript-eslint/switch-exhaustiveness-check': 'error',
    },
  },
);
