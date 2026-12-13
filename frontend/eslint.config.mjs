import ts from 'typescript-eslint';
const libraries = ['api', 'components', 'today', 'onboarding', 'forecast', 'commitments'];
export default [
  ...ts.configs.recommended,
  ...['oggio', ...libraries].map((project) => {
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
              ...libraries.concat('oggio').map((n) => '**/' + n + '/src/**'),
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
  { files: ['projects/oggio/**/*.ts'], rules: { 'no-restricted-syntax': 'off' } },
];
