import { expect, type Page } from '@playwright/test';
import type { Day, Pick } from '@oggio/api';

export const messages = ['success', 'info', 'warning'] as const;
export const states = [
  'default',
  'one',
  'edge',
  'loading',
  'error',
  'empty',
  'rephrasing',
  'rephrased',
  ...messages,
] as const;
export type TodayState = (typeof states)[number];

const lead: Pick = {
  id: 'story',
  ages: 'Ages 3–8',
  title: 'Animal tales storytime',
  venue: 'Rockcliffe Park branch, Ottawa Public Library',
  when: '11:00 AM – 11:45 AM',
  minutes: 6,
  travel: 'drive',
  price: 'Free',
  reason: "Ada loves animals, a 6-minute drive away. It starts after Ada's Ballet.",
  verifiedToday: true,
  confidence: 'Verified',
  url: 'https://booking.biblioottawalibrary.ca/en/rss-events',
};
const other: Pick = {
  ...lead,
  id: 'dig',
  ages: 'Ages 5+',
  title: 'Dinosaur dig and Lego build',
  venue: 'Main branch, Ottawa Public Library',
  when: '2:00 PM – 3:30 PM',
  minutes: 14,
  reason: 'Leo loves dinosaurs, a 14-minute drive away.',
};
const edge: Pick = {
  ...lead,
  ages: 'All ages',
  title: 'Saturday drop-in: build, paint and tell stories with the Ottawa Children’s Festival team',
  venue: 'St-Laurent branch, Ottawa Public Library — Community Room B, lower level',
  minutes: 24,
  price: 'Check price',
  when: '10:30 AM · end unlisted',
  reason: 'A 24-minute drive that fits your schedule.',
};
const household = {
  next: null,
  placeName: 'Ottawa',
  steps: Object.entries({
    name: ['Maya'],
    'child1-name': ['Leo'],
    'child2-name': ['Ada'],
    location: ['45.42', '-75.7', 'America/Toronto'],
    cars: ['One'],
    travel: ['25'],
  }).map(([key, values]) => ({ key, values })),
};

export async function openToday(page: Page, state: TodayState) {
  const single = { one: lead, edge };
  const picks =
    state === 'empty' ? [] : state === 'one' || state === 'edge' ? [single[state]] : [lead, other];
  const today: Day = {
    date: '2026-06-13',
    confidence: picks[0]?.confidence ?? 'No picks',
    checkedCount: 14,
    picks,
    planLabel: 'Ada’s Ballet',
  };
  const week = [
    today,
    ...[
      'Sunday songs and stories',
      '',
      'Lego builders',
      'Pyjama storytime',
      '',
      'Family movie night',
    ].map((title, index) => ({
      date: '2026-06-' + (14 + index),
      checkedCount: 1,
      confidence: title ? 'Likely' : 'No picks',
      picks: title
        ? [
            {
              ...lead,
              title,
              reason: 'Luca loves live music, a 9-minute drive away. It starts after Mass.',
            },
          ]
        : [],
    })),
  ];

  await page.clock.setFixedTime(new Date('2026-06-13T12:40:00Z'));
  await page.addInitScript((state) => {
    Object.defineProperty(window, 'LanguageModel', {
      value: {
        availability: async () => 'available',
        create: async () => ({
          prompt: async () => {
            if (state === 'rephrasing') return new Promise(() => {});
            if (state === 'warning') throw new Error('Local model unavailable');
            return 'Ada gets an animal storytime right after her Ballet, a 6-minute drive away.';
          },
          destroy() {},
        }),
      },
      configurable: true,
    });
  }, state);
  const setup = {
    ...household,
    next: 'commitments',
    steps: [...household.steps, { key: 'commitments', values: null }],
  };
  let current = state === 'success' ? setup : household;
  await page.route('**/api/household', (route) => route.fulfill({ json: current }));
  await page.route('**/api/share', (route) => route.fulfill({ json: { available: false } }));
  await page.route('**/api/forecast?days=7', (route) => route.fulfill({ json: week }));
  await page.route('**/api/forecast?days=30', (route) =>
    route.fulfill({
      json: Array.from(
        { length: 30 },
        (_, i) =>
          week[i] ?? {
            date: new Date(Date.UTC(2026, 5, 13 + i)).toISOString().slice(0, 10),
            checkedCount: 0,
            picks: [],
            confidence: 'No picks',
          },
      ),
    }),
  );
  // The shipped mocks show a day with no rows under the picks.
  await page.route('**/api/today/carousels', (route) =>
    route.fulfill({ json: { carousels: [], total: 0 } }),
  );
  await page.route('**/api/today', (route) => {
    if (state === 'loading') return;
    if (state === 'error') return route.fulfill({ status: 503 });
    return route.fulfill({ json: today });
  });
  if (state === 'success' || state === 'info') {
    // Reach each notice through its real setup or plan change.
    await page.route('**/api/today/plans', (route) => route.fulfill({ json: [] }));
    await page.route('**/api/commitments', (route) =>
      route.request().method() === 'GET'
        ? route.fulfill({ json: [] })
        : route.fulfill({ json: { ...route.request().postDataJSON(), id: 'ballet' }, status: 201 }),
    );
    if (state === 'success') {
      await page.route('**/api/steps/commitments', (route) => {
        current = household;
        return route.fulfill({ json: { next: null } });
      });
      await page.goto('/setup/commitments');
      await page.getByRole('button', { name: 'No regular plans — finish' }).click();
    } else {
      await page.goto('/plans');
      await page
        .locator('og-plans header')
        .getByRole('button', { name: /^Add( a plan)?$/ })
        .click();
      await page.getByLabel('Activity').fill('Ballet');
      await page.getByRole('button', { name: 'Add plan', exact: true }).click();
      await expect(page.getByRole('heading', { name: 'Ballet' })).toBeVisible();
      await page.getByRole('link', { name: 'Today', exact: true }).click();
    }
    await expect(page.getByRole('button', { name: 'Dismiss' })).toBeVisible();
  } else {
    await page.goto('/today');
  }
  if (state === 'loading')
    return expect(page.getByText("Checking this morning's listings…")).toBeVisible();
  if (state === 'error') return expect(page.getByRole('alert')).toBeVisible();
  if (state === 'empty') return expect(page.getByText('Tomorrow looks good')).toBeVisible();
  // The reason and Rephrase wait behind each strip's ⋯ (L2-237).
  const more = page.getByRole('button', { name: /^More for / }).first();
  await expect(more).toBeVisible();
  if (state === 'rephrasing' || state === 'rephrased' || state === 'warning') {
    await more.click();
    const rephrase = page.getByRole('menuitem', { name: 'Rephrase on this device' });
    await rephrase.click();
    if (state === 'rephrasing') await expect(rephrase).toBeDisabled();
    else if (state === 'warning')
      await expect(page.getByText('Local wording is unavailable.')).toBeVisible();
    else await expect(page.getByText('Reworded on this device')).toBeVisible();
  }
  await page.mouse.move(0, 0);
  await page.evaluate(() => window.scrollTo(0, 0));
}
