import type { Step } from '@oggio/api';
export const setup: Step[] = [
  {
    key: 'name',
    question: 'What’s your first name?',
    percent: 6,
    kind: 'name',
    optional: false,
    options: null,
    values: null,
  },
  {
    key: 'partner',
    question: 'Are you with a partner?',
    percent: 15,
    kind: 'choice',
    optional: false,
    options: ['On my own', 'With a partner'],
    values: null,
  },
];
