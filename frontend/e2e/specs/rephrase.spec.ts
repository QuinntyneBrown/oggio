// Acceptance Test
// Traces to: L2-073, L2-074, L2-165, L2-181
// Description: Load the rewrite only on request and keep the original if the local session fails.
import type { Page, Response } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';
import { openToday } from '../fixtures/today';

test.use({ complete: true });

const warning = 'Local wording is unavailable.';

test('the local model receives the pick reason without the signed-in profile', async ({
  page,
  today,
}) => {
  const profile = {
    ...maya,
    name: 'Juniper Shaw',
    email: 'juniper@example.org',
    pictureUrl: 'https://lh3.googleusercontent.com/a/fictional-portrait',
  };
  await page.route(profile.pictureUrl, (route) =>
    route.fulfill({
      contentType: 'image/svg+xml',
      body: '<svg xmlns="http://www.w3.org/2000/svg" width="36" height="36"/>',
    }),
  );
  await signedIn(page, profile);
  const prompts: string[] = [];
  await page.exposeFunction('capturePrompt', (text: string) => prompts.push(text));
  await page.addInitScript(() => {
    Object.defineProperty(window, 'LanguageModel', {
      value: {
        availability: async () => 'available',
        create: async () => ({
          async prompt(text: string) {
            await Reflect.get(window, 'capturePrompt')(text);
            return '';
          },
          destroy() {},
        }),
      },
    });
  });
  const identified = page.waitForResponse('**/api/account');
  await today.open();
  expect(await (await identified).json()).toEqual(profile);
  await today.openMenu('Splash morning');
  await today.rephrase.click();
  await expect.poll(() => prompts.length).toBe(1);
  expect(prompts[0]).not.toContain(profile.pictureUrl);
  expect(prompts[0]).toContain('Mia loves swimming.');
  expect(prompts[0]).not.toContain(profile.name);
  expect(prompts[0]).not.toContain(profile.email);
});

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
  test('hides rephrasing and leaves its code unloaded when ' + state, async ({ today, page }) => {
    await page.addInitScript((state) => {
      Object.defineProperty(window, 'LanguageModel', {
        value: state === 'missing' ? undefined : { availability: async () => 'available' },
      });
      if (state === 'insecure') Object.defineProperty(window, 'isSecureContext', { value: false });
    }, state);
    const loaded = watchScripts(page);
    await today.open();
    await expect(today.heading('Splash morning')).toBeVisible();
    await today.openMenu('Splash morning');
    await expect(today.rephrase).toHaveCount(0);
    expect(await loaded()).toBe(false);
  });
}

for (const state of ['downloading', 'downloadable']) {
  test(
    'rechecks English availability and avoids a model download when ' + state,
    async ({ today, page }) => {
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
      await today.open();
      await today.openMenu('Splash morning');
      await today.rephrase.click();
      await expect(today.status).toContainText(warning);
      await expect(page.getByText('Why it fits: Mia loves swimming.')).toBeVisible();
    },
  );
}

// These open Today through their own API routes.
test.describe(() => {
  test.use({ mocked: false });

  test('loads local wording on demand and changes only the lead reason', async ({
    today,
    page,
  }) => {
    const loaded = watchScripts(page);
    // Today asks for its rows once the browser is idle. Let that go before watching requests.
    const rows = page.waitForRequest('**/api/today/carousels');
    await openToday(page, 'default');
    await rows;
    const alternative = today.alternative;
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
    await today.openMenu('Animal tales storytime');
    await today.rephrase.click();
    await expect(page.getByText('Reworded on this device')).toBeVisible();
    await expect(page.getByText(/Ada gets an animal storytime/)).toBeVisible();
    expect(await loaded()).toBe(true);
    expect(requests).toEqual([]);
    expect(await alternative.ariaSnapshot()).toBe(before);
  });

  test('announces a six-second timeout and restores the control', async ({ today, page }) => {
    test.setTimeout(20000);
    await openToday(page, 'rephrasing');
    await expect(today.status).toContainText(warning, { timeout: 10000 });
    await expect(page.getByText(/Ada loves animals, a 6-minute drive away/)).toBeVisible();
    await expect(today.rephrase).toBeEnabled();
    await expect(page.getByText('Reworded on this device')).toHaveCount(0);
  });
});
