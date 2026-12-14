import type { Household, Step } from '@oggio/api';
import { setup } from './setup';

// Saved steps in the same order as the two Household mocks.
export function household(solo = false): Household {
  const steps: Step[] = [];
  function answer(key: string, ...values: string[]) {
    const question = setup.find((step) => step.key === key.replace('child2', 'child1'))!;
    steps.push({ ...question, key, values });
  }
  answer('name', solo ? 'Anastasia-Marguerite' : 'Maya');
  answer('home', solo ? 'Just me' : 'Me, a partner and kids');
  if (!solo) {
    answer('partner-name', 'Luca');
    answer('partner-age', '38');
    answer('partner-interests', 'Live music', 'Cooking', 'Cycling');
    answer('child1-name', 'Leo');
    answer('child1-age', '8');
    answer('child1-interests', 'Swimming');
    answer('child1-more', 'Yes');
    answer('child2-name', 'Ada');
    answer('child2-age', '5');
    answer('child2-interests', 'Science');
    answer('child2-more', 'No');
  }
  answer('faith', ...(solo ? [] : ['Catholic']));
  answer('location', ...(solo ? ['43.65', '-79.38'] : ['45.42', '-75.7']), 'America/Toronto');
  answer('cars', solo ? 'None' : 'One');
  answer('travel', solo ? '20' : '25');
  answer('commitments');
  return { steps, next: null, placeName: solo ? 'Toronto' : 'Ottawa' };
}
