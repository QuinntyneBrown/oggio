import type { Page } from '@playwright/test';
import { setup } from './setup';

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
    return route.fulfill({
      json: { ...state, next: 'commitments', steps: [...steps, setup.at(-1)] },
    });
  });
  return writes;
}
