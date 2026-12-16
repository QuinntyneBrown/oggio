import type { Commitment, TodayPlan } from '@oggio/api';
import type { Page } from '@playwright/test';
import { day } from './day';
import { setup as questions } from './setup';

export const swimming: Commitment = {
  id: 'swim',
  name: 'Swimming',
  who: 'Leo',
  day: 'Tuesday',
  start: '16:00',
  end: '17:00',
  where: 'Pool',
};

export const storytime: TodayPlan = {
  id: 'today-1',
  title: 'Animal tales storytime',
  venue: 'Rockcliffe Park branch',
  date: '2026-07-11',
  start: '2026-07-11T11:00:00-04:00',
  end: '2026-07-11T11:45:00-04:00',
  eventId: 'event-story',
};

/** Serves the plans made for today. Adding one again answers with `refusal` when it is set. */
export async function mockTodayPlans(page: Page, saved: TodayPlan[]) {
  const removed = new Map<string, TodayPlan>();
  const state: { added: string[]; removed: string[]; refusal?: number } = {
    added: [],
    removed: [],
  };
  await page.route('**/api/today/plans', (route) => {
    const request = route.request();
    if (request.method() === 'GET') return route.fulfill({ json: saved });
    const { eventId } = request.postDataJSON() as { eventId: string };
    state.added.push(eventId);
    if (state.refusal) return route.fulfill({ status: state.refusal });
    const plan = { ...removed.get(eventId)!, id: 'again' };
    saved.push(plan);
    return route.fulfill({ status: 201, json: plan });
  });
  await page.route('**/api/today/plans/*', (route) => {
    const id = route.request().url().split('/').at(-1)!;
    state.removed.push(id);
    const index = saved.findIndex((plan) => plan.id === id);
    if (index >= 0) removed.set(saved[index].eventId, saved.splice(index, 1)[0]);
    return route.fulfill({ status: 204 });
  });
  return state;
}

/** Serves Maya's family with the given weekly plans, finished or on the last question. */
export async function mockPlans(page: Page, saved: Commitment[], onboarding = false) {
  const steps = structuredClone(questions);
  const answers: Record<string, string[]> = {
    name: ['Maya'],
    home: ['Me, a partner and kids'],
    'partner-name': ['Luca'],
    'child1-name': ['Leo'],
    location: ['43.65', '-79.38', 'America/Toronto'],
    cars: ['One'],
    travel: ['25'],
  };
  for (const step of steps) step.values = answers[step.key] ?? [];
  const household = { steps, next: onboarding ? 'commitments' : null };
  await page.route('**/api/household', (route) => route.fulfill({ json: household }));
  await page.route('**/api/steps/commitments', (route) => {
    household.next = null;
    return route.fulfill({ json: { next: null } });
  });
  await page.route('**/api/today', (route) => route.fulfill({ json: day }));
  await page.route('**/api/forecast?days=7', (route) =>
    route.fulfill({
      json: Array.from({ length: 7 }, (_, index) => ({
        ...day,
        date: `2026-07-${11 + index}`,
      })),
    }),
  );
  await page.route('**/api/today/plans', (route) => route.fulfill({ json: [] }));
  let created = 0;
  await page.route('**/api/commitments', (route) => {
    if (route.request().method() === 'GET') return route.fulfill({ json: saved });
    const id = ++created === 1 ? 'new' : 'new-' + created;
    const added = { ...route.request().postDataJSON(), id };
    saved.push(added);
    return route.fulfill({ json: added, status: 201 });
  });
  await page.route('**/api/commitments/*', (route) => {
    const request = route.request();
    const id = request.url().split('/').at(-1);
    const index = saved.findIndex((plan) => plan.id === id);
    if (index < 0) return route.fulfill({ status: 404 });
    if (request.method() === 'DELETE') {
      saved.splice(index, 1);
      return route.fulfill({ status: 204 });
    }
    saved[index] = { ...request.postDataJSON(), id };
    return route.fulfill({ json: saved[index] });
  });
}
