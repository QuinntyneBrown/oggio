import type { Commitment, Household, PersonAnswer } from '@oggio/api';
import type { Page } from '@playwright/test';
import { day } from './day';
import { freshChoices } from './personalisation';
import { setup } from './setup';
import { suggestions } from './similar';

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
    if (m.location().url === baseURL + '/api/today/carousels/gone' && m.text().includes('404'))
      return;
    // The share tests answer with the refusals the page explains.
    if (m.location().url.includes('/api/share') && /status of (400|409|410|429|503)/.test(m.text()))
      return;
    // A failed save says so on the page (L2-137 criterion 6).
    if (m.location().url.endsWith('/api/household/records') && /status of 503/.test(m.text()))
      return;
    // So do the tests of signing up for a collection's emails.
    if (
      /\/api\/collections\/[^/]+\/(signups|confirm)/.test(m.location().url) &&
      /status of (400|500|503)/.test(m.text())
    )
      return;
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
  let next: string | null = complete ? null : 'about';
  function group(key: string) {
    if (key === 'name' || key === 'home') return 'about';
    if (key.startsWith('partner-')) return 'partner';
    if (key.startsWith('child')) return 'children';
    if (key === 'cars' || key === 'travel') return 'driving';
    return key;
  }
  const state = (): Household => {
    const last = next ? steps.map((s) => group(s.key)).lastIndexOf(next) : steps.length - 1;
    return { next, steps: steps.slice(0, last + 1), total: steps.length };
  };

  function set(key: string, values: string[]) {
    steps.find((s) => s.key === key)!.values = values;
  }

  function person(key: string, answer: PersonAnswer) {
    set(key + '-name', [answer.name]);
    set(key + '-age', [String(answer.age)]);
    set(key + '-interests', answer.interests);
  }
  await page.route('**/*', (route) => {
    const req = route.request(),
      url = new URL(req.url());
    if (url.origin === baseURL) {
      const call = req.method() + ' ' + url.pathname;
      if (call === 'GET /api/home-pick/photo/original') return route.continue();
      if (call === 'GET /api/home-pick') return route.fulfill({ status: 204 });
      // An event has nothing similar unless the test says so.
      if (/^GET \/api\/events\/[0-9a-f]{16}\/recommendations$/.test(call))
        return route.fulfill({ json: suggestions([]) });
      // Restaurants stay out of feeds unless the test turns them on (L2-389).
      if (call === 'GET /api/restaurants/feed')
        return route.fulfill({ json: { enabled: false, restaurants: [] } });
      // A collection holds no restaurants unless the test says so (L2-383).
      if (/^GET \/api\/collections\/[a-z0-9-]+\/restaurants$/.test(call))
        return route.fulfill({ json: { restaurants: [] } });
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
      if (call === 'GET /api/personalisation') return route.fulfill({ json: freshChoices });
      if (call === 'GET /api/commitments') return route.fulfill({ json: plans });
      if (call === 'GET /api/today/plans') return route.fulfill({ json: [] });
      if (call === 'GET /api/today/carousels')
        return route.fulfill({ json: { carousels: [], total: 0 } });
      // Fewer than three events give no Top 10 row (L2-416).
      if (call === 'GET /api/today/top') return route.fulfill({ json: { events: [] } });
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
        next = 'about';
        return route.fulfill({ status: 204 });
      }
      if (call === 'GET /api/share') return route.fulfill({ json: { available: false } });
      if (call === 'GET /api/household')
        return route.fulfill(exists ? { json: state() } : { status: 401 });
      if (call === 'POST /api/household') {
        exists = true;
        return route.fulfill({ json: state() });
      }
      if (call.startsWith('PUT /api/steps/')) {
        const key = url.pathname.split('/').at(-1)!;
        const body = req.postDataJSON();
        if (!body || Array.isArray(body) || !state().steps.some((s) => group(s.key) === key))
          return route.fulfill({ status: 400 });
        switch (key) {
          case 'about': {
            const choice = ['solo', 'partner', 'kids', 'family'].indexOf(body.home);
            const label = setup[1].options![choice];
            if (!label || !body.name.trim()) return route.fulfill({ status: 400 });
            const existing = steps;
            steps = setup
              .filter(
                (s) =>
                  (!s.key.startsWith('partner-') || label.includes('partner')) &&
                  (!s.key.startsWith('child') || label.includes('kids')),
              )
              .map((s) => existing.find((saved) => saved.key === s.key) ?? structuredClone(s));
            set('name', [body.name.trim()]);
            set('home', [label]);
            break;
          }
          case 'partner':
            person('partner', body);
            break;
          case 'children': {
            const cards = body.children as PersonAnswer[];
            const saved = steps.filter((s) => !s.key.startsWith('child'));
            const fields = cards.flatMap((_, i) =>
              setup
                .filter((s) => s.key.startsWith('child1-'))
                .map((s) => ({ ...s, key: s.key.replace('child1-', 'child' + (i + 1) + '-') })),
            );
            saved.splice(
              saved.findIndex((s) => s.key === 'faith'),
              0,
              ...fields,
            );
            steps = saved;
            cards.forEach((card, i) => {
              person('child' + (i + 1), card);
              set('child' + (i + 1) + '-more', [i < cards.length - 1 ? 'Yes' : 'No']);
            });
            break;
          }
          case 'faith':
            set(key, body.faith ? [body.faith] : []);
            break;
          case 'location':
            set(key, body.point ?? ['43.65', '-79.38', 'America/Toronto']);
            break;
          case 'driving':
            set('cars', [['None', 'One', 'Two or more'][body.cars]]);
            set('travel', [String(body.minutes)]);
            break;
          case 'commitments':
            set(key, []);
            break;
          default:
            return route.fulfill({ status: 400 });
        }
        const path = [...new Set(steps.map((s) => group(s.key)))];
        next = path[path.indexOf(key) + 1] ?? null;
        return route.fulfill({ json: { next } });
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
