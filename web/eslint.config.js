// @ts-check
const eslint = require('@eslint/js');
const { defineConfig, globalIgnores } = require('eslint/config');
const tseslint = require('typescript-eslint');
const angular = require('angular-eslint');
const prettier = require('eslint-config-prettier/flat');

// Layer boundaries (web/AGENTS.md, "Architektura"). Cross-area imports go through the path aliases, so the rules
// match the aliases and, as a fallback, relative paths that climb into another area. ESLint does not merge rule
// options between config objects, so every area lists the full set of restrictions that applies to it.
const noMocks = {
  group: ['@mocks/*', '**/mocks/*'],
  message: 'Application code must not depend on mocks; only main.ts (dev) and tests may use them.',
};
// Relative fallbacks start with '../', so third-party paths such as '@angular/core/rxjs-interop' are not matched.
const noCoreOrFeatures = {
  group: ['@core/*', '@features/*', '../**/core/*', '../**/features/*'],
  message: 'shared/ is the lowest layer: it must not depend on core/ or features/.',
};
const noFeatures = {
  group: ['@features/*', '../**/features/*'],
  message:
    'A feature must not import another feature; move the shared code to shared/. Inside a feature use relative imports.',
};
const noHttp = {
  group: ['@api/*', '**/api/*', '@angular/common/http'],
  message:
    'Components do not talk to the API; use the store or API facade from the data-access/ folder of the feature.',
};

const restrictImports = (...patterns) => ({
  'no-restricted-imports': ['error', { patterns }],
});

// Tests may use mocks and HttpTestingController.
const ignoreTests = ['**/*.spec.ts'];

module.exports = defineConfig([
  // Generated code (Orval client, CRS-25) and build output are not linted.
  globalIgnores(['dist/', '.angular/', 'coverage/', 'src/app/api/']),
  {
    files: ['**/*.ts'],
    extends: [
      eslint.configs.recommended,
      tseslint.configs.recommended,
      tseslint.configs.stylistic,
      angular.configs.tsRecommended,
    ],
    processor: angular.processInlineTemplates,
    rules: {
      '@angular-eslint/directive-selector': [
        'error',
        {
          type: 'attribute',
          prefix: 'app',
          style: 'camelCase',
        },
      ],
      // Components on native elements use attribute selectors like Angular Material: `button[app-button]`.
      '@angular-eslint/component-selector': [
        'error',
        {
          type: ['element', 'attribute'],
          prefix: 'app',
          style: 'kebab-case',
        },
      ],
    },
  },
  {
    files: ['src/app/**/*.ts'],
    ignores: ignoreTests,
    rules: restrictImports(noMocks),
  },
  {
    files: ['src/app/core/**/*.ts'],
    ignores: ignoreTests,
    rules: restrictImports(noMocks, noFeatures),
  },
  {
    files: ['src/app/shared/**/*.ts'],
    ignores: ignoreTests,
    rules: restrictImports(noMocks, noCoreOrFeatures),
  },
  {
    files: ['src/app/shared/ui/**/*.ts'],
    ignores: ignoreTests,
    rules: restrictImports(noMocks, noCoreOrFeatures, noHttp),
  },
  {
    files: ['src/app/features/**/*.ts'],
    ignores: ignoreTests,
    rules: restrictImports(noMocks, noFeatures),
  },
  {
    files: ['src/app/features/*/pages/**/*.ts', 'src/app/features/*/ui/**/*.ts'],
    ignores: ignoreTests,
    rules: restrictImports(noMocks, noFeatures, noHttp),
  },
  {
    files: ['**/*.html'],
    extends: [angular.configs.templateRecommended, angular.configs.templateAccessibility],
    rules: {},
  },
  // Must stay last: turns off ESLint rules that conflict with Prettier formatting.
  prettier,
]);
