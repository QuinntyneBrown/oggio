// Acceptance Test
// Traces to: L2-073, L2-074
// Description: Load the rewrite only on request and keep the original if the local session fails.
import { expect, type Page, type Response } from '@playwright/test';
import { test } from '../fixtures/app';
import { openToday } from '../fixtures/today';

test.use({ complete: true });

const action = 'Rephrase on this device';
const warning = 'Local wording is unavailable.';

function watchScripts(page: Page) {
  const scripts: Response[] = [];
  page.on('response', (response) => {
    if (response.request().resourceType() === 'script') scripts.push(response);
  });
  return async () => {
    const contents = await Promise.all(scripts.map((s) => s.text()));
    return contents.some((script) => script.includes('Rewrite this explanation'));
  };
}

for (const state of ['insecure', 'missing']) {
  test('hides rephrasing and leaves its code unloaded when ' + state, async ({ home, page }) => {
    await page.addInitScript((state) => {
      Object.defineProperty(window, 'LanguageModel', {
        value: state === 'missing' ? undefined : { availability: async () => 'available' },
      });
      if (state === 'insecure') Object.defineProperty(window, 'isSecureContext', { value: false });
    }, state);
    const loaded = watchScripts(page);
    await home.open();
    await expect(home.heading('Splash morning')).toBeVisible();
    await expect(home.button(action)).toHaveCount(0);
    expect(await loaded()).toBe(false);
  });
}

for (const state of ['downloading', 'downloadable']) {
  test(
    'rechecks English availability and avoids a model download when ' + state,
    async ({ home, page }) => {
      await page.addInitScript((state) => {
        let checked = false;
        Object.defineProperty(window, 'LanguageModel', {
          value: {
            async availability(options: {
              expectedInputs: { languages: string[] }[];
              expectedOutputs: { languages: string[] }[];
            }) {
              if (
                options.expectedInputs[0].languages[0] !== 'en' ||
                options.expectedOutputs[0].languages[0] !== 'en'
              )
                return 'unavailable';
              if (checked) return state;
              checked = true;
              return 'available';
            },
            async create() {
              console.error('Unexpected model download');
            },
          },
        });
      }, state);
      await home.open();
      await home.go(action);
      await expect(page.getByRole('status')).toContainText(warning);
      await expect(page.getByText('Why it fits: Mia loves swimming.')).toBeVisible();
    },
  );
}

test('loads local wording on demand and changes only the lead reason', async ({ page }) => {
  const loaded = watchScripts(page);
  await openToday(page, 'default');
  const alternative = page.getByRole('region', { name: 'Also good today' });
  const before = await alternative.ariaSnapshot();
  expect(await loaded()).toBe(false);
  const requests: string[] = [];
  await page.route('**/*', (route) => {
    const req = route.request();
    const url = new URL(req.url());
    if (
      url.origin !== new URL(page.url()).origin ||
      req.method() !== 'GET' ||
      url.pathname.startsWith('/api/')
    ) {
      requests.push(req.url());
      return route.abort();
    }
    return route.continue();
  });
  await page.getByRole('button', { name: action }).click();
  await expect(page.getByText('Reworded on this device')).toBeVisible();
  await expect(page.getByText(/Ada gets an animal storytime/)).toBeVisible();
  expect(await loaded()).toBe(true);
  expect(requests).toEqual([]);
  expect(await alternative.ariaSnapshot()).toBe(before);
});

test('announces a six-second timeout and restores the control', async ({ page }) => {
  test.setTimeout(20000);
  await openToday(page, 'rephrasing');
  await expect(page.getByRole('status')).toContainText(warning, { timeout: 10000 });
  await expect(page.getByText(/Ada loves animals, a 6-minute drive away/)).toBeVisible();
  await expect(page.getByRole('button', { name: action })).toBeEnabled();
  await expect(page.getByText('Reworded on this device')).toHaveCount(0);
});
