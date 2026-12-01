import js from '@eslint/js';
import boundaries from 'eslint-plugin-boundaries';
import reactHooks from 'eslint-plugin-react-hooks';
import { defineConfig, globalIgnores } from 'eslint/config';
import globals from 'globals';
import tseslint from 'typescript-eslint';

// Generated code is never linted. It still counts as a target of the boundary rule below.
const generated = ['src/client/**', 'src/routeTree.gen.ts'];

const backendUrl = {
  selector: 'Literal[value=/^\\/(api|bff)\\//], TemplateElement[value.raw=/^\\/(api|bff)\\//]',
  message: 'Do not type a backend URL. Use the functions and query options of the generated client.',
};

const markupInRoute = {
  selector: 'JSXOpeningElement[name.type="JSXIdentifier"][name.name=/^[a-z]/]',
  message: 'A route file is glue only: the loader, the params and one page component. Put markup in a feature.',
};

export default defineConfig([
  globalIgnores(['dist', ...generated]),

  {
    files: ['**/*.{ts,tsx}'],
    extends: [js.configs.recommended, tseslint.configs.recommended, reactHooks.configs.flat['recommended-latest']],
    languageOptions: { globals: globals.browser },
  },

  // App code reaches the backend through the generated client only.
  {
    files: ['src/**/*.{ts,tsx}'],
    rules: {
      'no-restricted-globals': [
        'error',
        { name: 'fetch', message: 'Call the generated client in src/client. App code never calls fetch.' },
        { name: 'XMLHttpRequest', message: 'Call the generated client in src/client.' },
      ],
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            {
              group: ['**/client', '**/client/sdk.gen', '**/client/@tanstack/react-query.gen'],
              importNames: ['login', 'logout', 'loginOptions', 'loginQueryKey', 'logoutMutation'],
              message:
                'Sign-in and sign-out are browser navigations, not API calls. Use SignInPage and SignOutButton from features/auth.',
            },
          ],
        },
      ],
    },
  },
  {
    files: ['src/**/*.{ts,tsx}'],
    // urls.ts names the two backend paths on purpose. The route files get the same rule in the next block.
    ignores: ['src/features/auth/urls.ts', 'src/routes/**'],
    rules: { 'no-restricted-syntax': ['error', backendUrl] },
  },
  {
    files: ['src/routes/**/*.{ts,tsx}'],
    rules: { 'no-restricted-syntax': ['error', backendUrl, markupInRoute] },
  },

  // Dependencies point down only: entry files > routes > features > lib > client.
  {
    files: ['src/**/*.{ts,tsx}'],
    plugins: { boundaries },
    settings: {
      'boundaries/root-path': import.meta.dirname,
      'boundaries/include': ['src/**/*'],
      'boundaries/elements': [
        { type: 'routes', pattern: 'src/routes', partialMatch: false },
        { type: 'feature', pattern: 'src/features/*', capture: ['feature'], partialMatch: false },
        { type: 'lib', pattern: 'src/lib', partialMatch: false },
        { type: 'client', pattern: 'src/client', partialMatch: false },
      ],
      // The files directly in src start the app: main.tsx, the generated route tree, the stylesheet.
      'boundaries/files': [{ category: 'entry', pattern: 'src/*' }],
      'import/resolver': { typescript: { project: './tsconfig.app.json' } },
    },
    rules: {
      // Every file under src is an entry file or belongs to one of the elements above.
      'boundaries/no-unknown-files': 'error',
      'boundaries/no-unknown-dependencies': 'error',
      'boundaries/dependencies': [
        'error',
        {
          default: 'disallow',
          message:
            'This import breaks the dependency rule. Dependencies point down only: main.tsx > routes > features > lib > client. Use a feature through its index.ts only.',
          policies: [
            // Packages from node_modules are not part of this rule.
            { allow: { to: { module: { origin: ['external', 'core'] } } } },
            {
              from: { file: { categories: 'entry' } },
              allow: { to: [{ file: { categories: 'entry' } }, { element: { type: ['routes', 'lib', 'client'] } }] },
            },
            {
              from: { element: { type: ['routes', 'feature'] } },
              allow: { to: { element: { type: ['lib', 'client'] } } },
            },
            {
              from: { element: { type: 'lib' } },
              allow: { to: { element: { type: 'client' } } },
            },
            // A feature is used through its index.ts only: by main.tsx, by a route or by another feature.
            {
              from: [{ file: { categories: 'entry' } }, { element: { type: ['routes', 'feature'] } }],
              allow: { to: { element: { type: 'feature', fileInternalPath: 'index.ts' } } },
            },
          ],
        },
      ],
    },
  },
]);
