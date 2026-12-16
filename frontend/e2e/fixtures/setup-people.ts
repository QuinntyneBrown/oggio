import type { Page } from '@playwright/test';
import { setup } from './setup';

export async function peopleSetup(
  page: Page,
  next: 'partner' | 'children',
  saved: Record<string, string[]> = {},
) {
  const values: Record<string, string[]> = {
    name: ['Maya'],
    home: [next === 'partner' ? 'Me and a partner' : 'Me and my kids'],
    ...saved,
  };
  const steps = setup
    .filter((step) => !step.key.startsWith(next === 'partner' ? 'child' : 'partner-'))
    .map((step) => ({ ...step, values: values[step.key] ?? null }));
  if (next === 'children' && saved['child2-name']) {
    for (const step of setup.filter((s) => s.key.startsWith('child1-'))) {
      const key = step.key.replace('child1-', 'child2-');
      steps.push({ ...step, key, values: saved[key] ?? null });
    }
  }
  const writes: { key: string; body: unknown }[] = [];
  const state = { next: String(next), steps };
  await page.route('**/api/household', (route) => route.fulfill({ json: state }));
  await page.route('**/api/steps/*', (route) => {
    const request = route.request();
    writes.push({
      key: request.method() + ' ' + new URL(request.url()).pathname,
      body: request.postDataJSON(),
    });
    state.next = 'faith';
    return route.fulfill({ json: { next: state.next } });
  });
  return writes;
}

export async function peopleProof(page: Page, name: string) {
  if (process.env['PEOPLE_REVIEW']) {
    await page.evaluate(() => window.scrollTo(0, 0));
    await page.screenshot({
      path: '../.cache/people-' + name + '.png',
      fullPage: !name.startsWith('children'),
      animations: 'disabled',
    });
  }
}
