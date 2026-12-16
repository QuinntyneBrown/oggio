import type { Commitment, Household } from '@oggio/api';
import type { Page } from '@playwright/test';
import { day } from './day';
import { setup } from './setup';

export interface MockOptions {
  /** Start with a finished household for Ada, living alone in Toronto. */
  complete: boolean;
  /** Return no picks for today. */
  empty: boolean;
}

/**
 * Serves the whole API in memory and refuses every other request. Returns the unexpected
 * requests and browser errors, which a test must end without.
 */
export async function mockApi(page: Page, baseURL: string, { complete, empty }: MockOptions) {
  const errors: string[] = [];
  page.on('pageerror', (e) => errors.push(e.message));
  page.on('console', (m) => {
    if (m.location().url === baseURL + '/api/household' && m.text().includes('401')) return;
    if (m.type() === 'error') errors.push(m.text());
  });
  await page.clock.setFixedTime(new Date('2026-07-11T12:00:00Z'));
  const plans: Commitment[] = [];
  let exists = complete;
  let steps = structuredClone(setup);
  if (complete) {
    steps = steps.filter(
      (step) => !step.key.startsWith('partner-') && !step.key.startsWith('child'),
    );
    steps.find((s) => s.key === 'name')!.values = ['Ada'];
    steps.find((s) => s.key === 'home')!.values = ['Just me'];
    steps.find((s) => s.key === 'faith')!.values = [];
    steps.find((s) => s.key === 'location')!.values = ['43.65', '-79.38', 'America/Toronto'];
    steps.find((s) => s.key === 'cars')!.values = ['One'];
    steps.find((s) => s.key === 'travel')!.values = ['25'];
    steps.find((s) => s.key === 'commitments')!.values = [];
  }
  let index = complete ? steps.length : 0;
  const state = (): Household => ({
    next: steps[index]?.key ?? null,
    steps: steps.slice(0, index + 1),
    total: steps.length,
  });
  await page.route('**/*', (route) => {
    const req = route.request(),
      url = new URL(req.url());
    if (url.origin === baseURL) {
      const call = req.method() + ' ' + url.pathname;
      if (call === 'GET /api/home-pick') return route.fulfill({ status: 204 });
      // Accounts are optional. The sign-in page asks only whether Google sign-in is switched on.
      if (call === 'GET /api/auth/state')
        return route.fulfill({ json: { configured: true, pendingEmail: null } });
      if (call === 'GET /api/forecast' && ['?days=7', '?days=30'].includes(url.search)) {
        const days = Array.from({ length: Number(url.searchParams.get('days')) }, (_, i) => ({
          ...day,
          date: new Date(Date.UTC(2026, 6, 11 + i)).toISOString().slice(0, 10),
        }));
        return route.fulfill({ json: days });
      }
      if (call === 'GET /api/today')
        return route.fulfill({ json: empty ? { ...day, checkedCount: 0, picks: [] } : day });
      if (call === 'GET /api/commitments') return route.fulfill({ json: plans });
      if (call === 'POST /api/commitments') {
        const item: Commitment = {
          ...req.postDataJSON(),
          id: '7a7222ac-6209-4cbd-8b66-5fba43335833',
        };
        plans.push(item);
        return route.fulfill({ json: item, status: 201 });
      }
      if (call === 'DELETE /api/household') {
        exists = false;
        plans.length = 0;
        steps = structuredClone(setup);
        index = 0;
        return route.fulfill({ status: 204 });
      }
      if (call === 'GET /api/household')
        return route.fulfill(exists ? { json: state() } : { status: 401 });
      if (call === 'POST /api/household') {
        exists = true;
        return route.fulfill({ json: state() });
      }
      if (call === 'PUT /api/steps/about') {
        const { name, home } = req.postDataJSON();
        const choice = ['solo', 'partner', 'kids', 'family'].indexOf(home);
        const label = setup[1].options![choice];
        if (!label || !name.trim()) return route.fulfill({ status: 400 });
        steps[0].values = [name.trim()];
        steps[1].values = [label];
        steps = steps.filter(
          (step) =>
            (!step.key.startsWith('partner-') || label.includes('partner')) &&
            (!step.key.startsWith('child') || label.includes('kids')),
        );
        index = 2;
        return route.fulfill({ json: { next: state().next } });
      }
      if (call === 'PUT /api/steps/' + steps[index]?.key) {
        const body = req.postDataJSON();
        const values = Array.isArray(body)
          ? body
          : (body.point ?? [body.place ?? body.faith].filter(Boolean));
        steps[index++].values = values;
        if (call.endsWith('/cars') && values[0] === 'None') {
          steps[index].question = "Furthest you'll travel";
        }
        return route.fulfill({ json: { next: state().next } });
      }
      if (
        !url.pathname.startsWith('/api/') &&
        (req.resourceType() === 'document' ||
          url.pathname === '/images/charlie-brown-christmas.jpg' ||
          /\.(css|js|svg|ico|woff2)$/.test(url.pathname))
      )
        return route.continue();
    }
    errors.push(url.href);
    return route.abort();
  });
  return errors;
}
