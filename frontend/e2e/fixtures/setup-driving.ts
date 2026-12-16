import { readFileSync } from 'node:fs';
import type { Page } from '@playwright/test';
import { setup } from './setup';

// The .NET suite checks each distance with StraightLine and fictional coordinates.
export const reach = JSON.parse(
  readFileSync('../backend/tests/Oggio.Tests/Fixtures/travel-reach.json', 'utf8'),
) as { minutes: number; driving: number; walking: number }[];

export async function drivingSetup(page: Page, cars?: string, minutes?: number) {
  const values: Record<string, string[] | null> = {
    name: ['Maya'],
    home: ['Just me'],
    faith: [],
    location: ['45.42', '-75.70', 'America/Toronto'],
    cars: cars ? [cars] : null,
    travel: minutes ? [String(Math.min(60, minutes))] : null,
  };
  const steps = setup.filter((s) => s.key in values).map((s) => ({ ...s, values: values[s.key] }));
  const state = { next: 'driving', steps, travelLimit: minutes };
  await page.route('**/api/household', (route) => route.fulfill({ json: state }));
  const writes: { path: string; body: unknown }[] = [];
  await page.route('**/api/steps/*', (route) => {
    const request = route.request();
    writes.push({ path: new URL(request.url()).pathname, body: request.postDataJSON() });
    state.next = 'commitments';
    if (!steps.some((s) => s.key === 'commitments')) steps.push({ ...setup.at(-1)!, values: null });
    return route.fulfill({ json: { next: state.next } });
  });
  return writes;
}

export async function travelProof(page: Page, state: string) {
  if (!process.env['TRAVEL_REVIEW']) return;
  await page.evaluate(() => window.scrollTo(0, 0));
  await page.screenshot({
    path: '../.cache/travel-' + state + '.png',
    fullPage: true,
    animations: 'disabled',
  });
}
