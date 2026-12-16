import ts from 'typescript-eslint';
const libraries = ['api', 'components', 'today', 'onboarding', 'forecast', 'commitments'];
export default [
  // Copies of shipped mocks, kept exactly as they were.
  { ignores: ['e2e/references/**'] },
  ...ts.configs.recommended,
  ...['oggio', 'admin', ...libraries].map((project) => {
    const allowed =
      project === 'oggio'
        ? libraries
        : project === 'api' || project === 'components'
          ? []
          : ['api', 'components'];
    return {
      files: [`projects/${project}/**/*.ts`],
      rules: {
        '@typescript-eslint/no-restricted-imports': [
          'error',
          {
            paths: libraries
              .filter((k) => !allowed.includes(k))
              .map((k) => ({
                name: '@oggio/' + k,
                allowTypeImports: project === 'components' && k === 'api',
              })),
            patterns: [
              '@oggio/*/*',
              '**/projects/**',
              ...libraries.concat('oggio', 'admin').map((n) => '**/' + n + '/src/**'),
            ],
          },
        ],
        'no-restricted-syntax': [
          'error',
          {
            selector: "ImportExpression:not([source.value='./local-reasons'])",
            message: 'Load features from the app shell.',
          },
        ],
      },
    };
  }),
  { files: ['projects/{oggio,admin}/**/*.ts'], rules: { 'no-restricted-syntax': 'off' } },
  {
    files: ['e2e/{specs,live}/admin*.spec.ts'],
    rules: {
      'no-restricted-syntax': [
        'error',
        {
          selector:
            'ObjectPattern > Property[key.name=/^(page|context|browser)$/], MemberExpression[property.name="page"]',
          message: 'Use an admin page object. Keep browser setup in the Playwright fixture.',
        },
        {
          selector:
            'CallExpression[callee.property.name=/^(getBy.+|locator|click|press|fill|check|setInputFiles|dispatchEvent|evaluate|goto|route)$/]',
          message: 'Move browser locators and interactions into the page object or fixture.',
        },
      ],
    },
  },
];
