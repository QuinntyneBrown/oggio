import type { Household, Step } from '@oggio/api';
import { expect, type Page } from '@playwright/test';
import { setup } from './setup';

// Saved steps in the same order as the two Household mocks.
export function household(solo = false): Household {
  const steps: Step[] = [];
  function answer(key: string, ...values: string[]) {
    const question = setup.find((step) => step.key === key.replace('child2', 'child1'))!;
    const step = { ...question, key, values };
    const name = steps.find((s) => s.key === key.split('-')[0] + '-name')?.values?.[0];
    if (step.kind === 'age') step.question = `How old is ${name}?`;
    if (step.kind === 'interests') step.question = `What does ${name} love?`;
    if (key === 'travel' && solo) step.question = "Furthest you'll travel";
    steps.push(step);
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

export async function editHousehold(page: Page, state = household(), afterSave?: () => void) {
  const saved: [string, string[]][] = [];
  await page.route('**/api/household', (route) => route.fulfill({ json: state }));
  await page.route('**/api/steps/*', (route) => {
    const request = route.request();
    const url = new URL(request.url());
    const key = url.pathname.split('/').at(-1)!;
    expect(request.method()).toBe('PUT');
    expect(url.search).toBe('?returnToHousehold=true');
    const values: string[] = request.postDataJSON();
    saved.push([key, values]);
    state.steps.find((s) => s.key === key)!.values = values;
    afterSave?.();
    return route.fulfill({ json: { next: state.next } });
  });
  await page.goto('/household');
  return saved;
}

/** Each write acknowledges the next group. A read returns the saved household. */
export async function editGroups(page: Page, state = household(), ...responses: Household[]) {
  const writes: [string, unknown][] = [];
  await page.route('**/api/household', (route) => route.fulfill({ json: state }));
  await page.route('**/api/steps/*', (route) => {
    const request = route.request();
    const url = new URL(request.url());
    expect(request.method()).toBe('PUT');
    expect(url.search).toBe('?returnToHousehold=true');
    writes.push([url.pathname.split('/').at(-1)!, request.postDataJSON()]);
    state = responses.shift() ?? state;
    return route.fulfill({ json: { next: state.next } });
  });
  await page.goto('/household');
  return writes;
}

/** A household partway through first-time setup, at `key`. Solo means one person at home. */
export async function resumeSetup(page: Page, key: string, partner = 'Luca', solo = false) {
  const state = namePartner(household(solo), partner);
  const at = state.steps.findIndex((step) => step.key === key);
  state.steps.slice(at).forEach((step) => (step.values = null));
  state.next = key;
  await page.route('**/api/household', (route) => route.fulfill({ json: state }));
  await page.goto('/setup/' + key);
}

/** Put a name into the partner's answer and the questions that repeat it. */
export function namePartner(state: Household, name: string) {
  for (const step of state.steps) {
    if (step.key === 'partner-name') step.values = [name];
    if (step.key === 'partner-interests') step.question = `What does ${name} love?`;
  }
  return state;
}
